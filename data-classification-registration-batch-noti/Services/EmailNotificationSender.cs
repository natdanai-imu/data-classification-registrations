using batch.Interfaces;
using batch.Models;
using batch.Config;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MimeKit;

namespace batch.Services;

public class EmailNotificationSender : INotificationSender
{
    private readonly EmailSettings _settings;
    private readonly MessagesOptions _messages;
    private readonly ILogger<EmailNotificationSender> _logger;
    private readonly IMongoCollection<NotificationMessage> _mongoCollection;
    private readonly SenderAccountResolver _accountResolver;
    private readonly string _senderName;

    public EmailNotificationSender(
        IOptions<EmailSettings> settings,
        IOptions<MessagesOptions> messages,
        IMongoClient mongoClient,
        IOptions<MongoDbSettings> mongoSettings,
        ILogger<EmailNotificationSender> logger)
    {
        _settings = settings.Value;
        _messages = messages.Value;
        _logger = logger;
        _senderName = _settings.SenderName;
        _accountResolver = new SenderAccountResolver(settings.Value);
        var db = mongoClient.GetDatabase(mongoSettings.Value.DatabaseName);
        _mongoCollection = db.GetCollection<NotificationMessage>(
            mongoSettings.Value.CollectionNames.NotificationSender);
    }

    public string Channel => _settings.ChannelName;

    public async Task<NotificationSendResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {

        if (_settings.MinDelayMs > 0)
        {
            await Task.Delay(_settings.MinDelayMs, ct);
        }

        var to = ResolveRecipient(message);
        if (to.Count == 0)
        {
            _logger.LogWarning("{Msg}", _messages.NoRecipient);
            return NotificationSendResult.Fail(_messages.NoRecipient);
        }

        var account = ResolveAccount(message);
        if (account == null)
        {
            _logger.LogWarning("{Msg}", _messages.NoSenderConfigured);
            return NotificationSendResult.Fail(_messages.NoSenderConfigured);
        }


        try
        {
            var mime = BuildMimeMessage(message, to, account, _senderName);
            using var client = new SmtpClient();
            if (_settings.AcceptInvalidCertificates)
                client.ServerCertificateValidationCallback = (_, _, _, _) => true;

            await ConnectAndAuthenticateAsync(client, account, ct);
            await client.SendAsync(mime, ct);
            await client.DisconnectAsync(true, ct);

            LogEmailSent(string.Join(", ", to), message);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("{Msg}", _messages.EmailTimedOut);
            return NotificationSendResult.Fail(_messages.EmailTimedOut);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Msg}",
                _messages.EmailFailed.Replace("{To}", string.Join(", ", to)));
            return NotificationSendResult.Fail(ex.Message);
        }

        await PersistAsync(message, to);
        return NotificationSendResult.Ok();
    }

    public async Task<IReadOnlyList<NotificationSendResult>> SendBatchAsync(
        IReadOnlyList<NotificationMessage> messages,
        CancellationToken ct)
    {
        var results = new NotificationSendResult[messages.Count];
        if (messages.Count == 0)
            return results;



        var byAccount = new Dictionary<SmtpProfile, List<(int index, NotificationMessage message, IReadOnlyList<string> to)>>();
        foreach (var (index, message) in messages.Select((m, i) => (i, m)))
        {
            var to = ResolveRecipient(message);
            if (to.Count == 0)
            {
                _logger.LogWarning("{Msg}", _messages.NoRecipient);
                results[index] = NotificationSendResult.Fail(_messages.NoRecipient);
                continue;
            }

            var account = ResolveAccount(message);
            if (account == null)
            {
                _logger.LogWarning("{Msg}", _messages.NoSenderConfigured);
                results[index] = NotificationSendResult.Fail(_messages.NoSenderConfigured);
                continue;
            }

            if (!byAccount.TryGetValue(account, out var list))
            {
                list = new List<(int, NotificationMessage, IReadOnlyList<string>)>();
                byAccount[account] = list;
            }

            list.Add((index, message, to));
        }

        var tasks = byAccount.Select(async kvp =>
        {
            var (account, items) = (kvp.Key, kvp.Value);
            SmtpClient? client = null;
            try
            {
                client = new SmtpClient();
                if (_settings.AcceptInvalidCertificates)
                    client.ServerCertificateValidationCallback = (_, _, _, _) => true;

                await ConnectAndAuthenticateAsync(client, account, ct);

                foreach (var (index, message, to) in items)
                {

                    if (_settings.MinDelayMs > 0)
                        await Task.Delay(_settings.MinDelayMs, ct);

                    try
                    {
                        var mime = BuildMimeMessage(message, to, account, _senderName);
                        await client.SendAsync(mime, ct);
                        LogEmailSent(string.Join(", ", to), message);
                        results[index] = NotificationSendResult.Ok();
                    }
                    catch (OperationCanceledException)
                    {
                        _logger.LogWarning("{Msg}", _messages.EmailTimedOut);
                        results[index] = NotificationSendResult.Fail(_messages.EmailTimedOut);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "{Msg}",
                            _messages.EmailFailed.Replace("{To}", string.Join(", ", to)));
                        results[index] = NotificationSendResult.Fail(ex.Message);
                    }



                    if (results[index].Success)
                        await PersistAsync(message, to);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("{Msg}", _messages.EmailTimedOut);
                foreach (var (index, _, _) in items)
                    results[index] = NotificationSendResult.Fail(_messages.EmailTimedOut);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{Msg}",
                    _messages.EmailConnectFailed.Replace("{Account}", account.Username));
                foreach (var (index, _, _) in items)
                    results[index] = NotificationSendResult.Fail(ex.Message);
            }
            finally
            {
                if (client != null)
                {
                    try { await client.DisconnectAsync(true, ct); } catch {             }
                    client.Dispose();
                }
            }
        });

        await Task.WhenAll(tasks);

        return results;
    }

    private IReadOnlyList<string> ResolveRecipient(NotificationMessage message)
    {


        if (message.Recipients is { Count: > 0 })
            return message.Recipients;

        if (!string.IsNullOrWhiteSpace(message.To))
            return [message.To];

        return _settings.DefaultTo;
    }

    private SmtpProfile? ResolveAccount(NotificationMessage message)
    {
        var department = message.Metadata?.TryGetValue(_messages.MetadataDepartmentKey, out var deptValue) == true
            ? deptValue?.ToString() ?? ""
            : "";

        return _accountResolver.Resolve(department)
            ?? _settings.Senders.Values.FirstOrDefault();
    }

    private static MimeMessage BuildMimeMessage(
        NotificationMessage message, IReadOnlyList<string> to, SmtpProfile account, string senderName)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(account.FromName ?? senderName, account.FromEmail));
        foreach (var recipient in to)
            mime.To.Add(new MailboxAddress(senderName, recipient));
        mime.Subject = message.Subject;

        var body = new BodyBuilder();
        if (!string.IsNullOrWhiteSpace(message.HtmlBody))
            body.HtmlBody = message.HtmlBody;
        body.TextBody = message.Body;
        mime.Body = body.ToMessageBody();
        return mime;
    }

    private static async Task ConnectAndAuthenticateAsync(
        SmtpClient client, SmtpProfile account, CancellationToken ct)
    {
        var socketOptions = account.UseSsl
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTlsWhenAvailable;

        // Password จาก ENV (ถ้ากำหนด PasswordEnv) — ไม่เก็บ secret ในไฟล์
        var password = account.Password;
        if (!string.IsNullOrWhiteSpace(account.PasswordEnv))
        {
            var envVal = Environment.GetEnvironmentVariable(account.PasswordEnv);
            if (!string.IsNullOrWhiteSpace(envVal))
                password = envVal;
        }

        await client.ConnectAsync(account.Host, account.Port, socketOptions, ct);
        await client.AuthenticateAsync(
            new MailKit.Security.SaslMechanismLogin(account.Username, password), ct);
    }

    private void LogEmailSent(string to, NotificationMessage message)
    {
        _logger.LogInformation(
            "{Msg}", _messages.EmailSent
                .Replace("{To}", to)
                .Replace("{Subject}", message.Subject ?? ""));
    }

    private async Task PersistAsync(NotificationMessage message, IReadOnlyList<string> to)
    {

        try
        {
            var slim = new NotificationMessage
            {
                Id = ObjectId.GenerateNewId(),
                To = to.Count > 0 ? to[0] : "",
                Recipients = to.ToList(),
                Subject = message.Subject ?? "",
                Body = "",
                HtmlBody = null,
                CreatedAt = message.CreatedAt == default ? DateTime.UtcNow : message.CreatedAt,
                Metadata = message.Metadata
            };

            await _mongoCollection.InsertOneAsync(slim, cancellationToken: CancellationToken.None);

            _logger.LogInformation(
                "{Msg}", _messages.EmailSaved
                    .Replace("{Id}", slim.Id.ToString())
                    .Replace("{Subject}", message.Subject ?? ""));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "{Msg}",
                _messages.EmailSaveFailed
                    .Replace("{To}", string.Join(", ", to))
                    .Replace("{Subject}", message.Subject ?? ""));
        }
    }
}
