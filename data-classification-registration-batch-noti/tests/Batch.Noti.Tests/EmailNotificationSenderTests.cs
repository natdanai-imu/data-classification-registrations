using batch.Models;
using batch.Config;
using batch.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Xunit;

namespace Batch.Noti.Tests;





public class EmailNotificationSenderTests : IDisposable
{
    private static readonly string TestDbName =
        $"Data_Classification_Test_Sender_{Guid.NewGuid():N}"[..42];

    private readonly IMongoClient _client;

    public EmailNotificationSenderTests()
    {
        MongoTestSetup.EnsureDateTimeUtcSerializer();
        _client = new MongoClient("mongodb://localhost:27017/");
    }

    public void Dispose()
    {
        _client.DropDatabase(TestDbName);
    }

    private static bool SinkAvailable()
    {
        try
        {
            using var tcp = new System.Net.Sockets.TcpClient();
            tcp.Connect("127.0.0.1", 2525);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private EmailNotificationSender BuildSender()
    {
        var mongoOptions = Options.Create(new MongoDbSettings
        {
            ConnectionString = "mongodb://localhost:27017/",
            DatabaseName = TestDbName,
            CollectionNames = new CollectionNames
            {
                Destructions = "destructions",
                FailedNotifications = "failedNotifications",
                NotificationSender = "notificationSender",
                DeletedDestructions = "deleted_destructions",
                DeletedDestructionRefField = "destructionId"
            },
            Connection = new ConnectionSettings { ServerSelectionTimeoutSeconds = 3 }
        });

        var emailOptions = Options.Create(new EmailSettings
        {
            DefaultTo = ["fallback@test.com", "org@test.com"],
            MinDelayMs = 0,
            Senders = new Dictionary<string, SmtpProfile>
            {
                ["Smtp"] = new()
                {
                    Host = "127.0.0.1",
                    Port = 2525,
                    Username = "sink-user",
                    Password = "sink-pass",
                    FromEmail = "from@test.com",
                    FromName = "Sink Test",
                    UseSsl = false
                }
            },
            DepartmentSenders = new Dictionary<string, string> { ["ITL2_INFRA"] = "Smtp" }
        });

        return new EmailNotificationSender(
            emailOptions,
            Options.Create(new MessagesOptions()),
            _client,
            mongoOptions,
            NullLogger<EmailNotificationSender>.Instance);
    }

    [SkippableFact]
    public async Task SendAsync_ToLocalSink_Succeeds()
    {
        Skip.If(!SinkAvailable(), "SMTP sink not running on 127.0.0.1:2525");

        var sender = BuildSender();

        var result = await sender.SendAsync(
            new NotificationMessage
            {
                To = "recipient@test.com",
                Subject = "E2E test subject",
                Body = "E2E plain body",
                HtmlBody = "<html><body><b>E2E html body</b></body></html>",
                Metadata = new Dictionary<string, object> { ["department"] = "ITL2_INFRA" }
            },
            CancellationToken.None);

        Assert.True(result.Success, $"Send failed: {result.Error}");
        Assert.Null(result.Error);
    }

    [SkippableFact]
    public async Task SendAsync_NoRecipient_FallsBackToDefaultTo()
    {
        Skip.If(!SinkAvailable(), "SMTP sink not running on 127.0.0.1:2525");

        var sender = BuildSender();

        var result = await sender.SendAsync(
            new NotificationMessage
            {
                To = "",
                Subject = "s",
                Body = "b",
                Metadata = new Dictionary<string, object> { ["department"] = "ITL2_INFRA" }
            },
            CancellationToken.None);

        Assert.True(result.Success, $"Send failed: {result.Error}");


        var db = _client.GetDatabase(TestDbName);
        var slim = await db.GetCollection<NotificationMessage>("notificationSender")
            .Find(_ => true).FirstAsync();
        Assert.Equal("fallback@test.com", slim.To);
        Assert.Equal(["fallback@test.com", "org@test.com"], slim.Recipients);
    }
}
