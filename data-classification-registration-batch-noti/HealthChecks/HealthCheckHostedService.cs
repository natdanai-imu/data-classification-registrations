using System.Net;
using System.Text;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using batch.Config;

namespace batch.HealthChecks;

public class HealthCheckHostedService : BackgroundService
{
    private readonly HealthCheckService _healthCheckService;
    private readonly ILogger<HealthCheckHostedService> _logger;
    private readonly int _port;
    private readonly HealthCheckSettings _hcSettings;
    private readonly MessagesOptions _messages;

    public HealthCheckHostedService(
        HealthCheckService healthCheckService,
        ILogger<HealthCheckHostedService> logger,
        int port,
        IOptions<HealthCheckSettings> hcSettings,
        IOptions<MessagesOptions> messages)
    {
        _healthCheckService = healthCheckService;
        _logger = logger;
        _port = port;
        _hcSettings = hcSettings.Value;
        _messages = messages.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var listener = new HttpListener();
        listener.Prefixes.Add($"{_hcSettings.ListenerHost}:{_port}/");
        try
        {
            listener.Start();
            _logger.LogInformation(
                "{Msg}", _messages.HcStarted.Replace("{Port}", _port.ToString()));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "{Msg}",
                _messages.HcStartFailed.Replace("{Port}", _port.ToString()));
            return;
        }

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var context = await listener.GetContextAsync()
                    .WaitAsync(ct)
                    .ConfigureAwait(false);

                _ = HandleRequestAsync(context, ct);
            }
        }
        catch (OperationCanceledException)
        {

        }
        finally
        {
            listener.Stop();
            listener.Close();
        }
    }

    private async Task HandleRequestAsync(
        HttpListenerContext context,
        CancellationToken ct)
    {
        var response = context.Response;
        try
        {
            var result = await _healthCheckService
                .CheckHealthAsync(ct)
                .ConfigureAwait(false);

            response.StatusCode = result.Status == HealthStatus.Healthy
                ? (int)HttpStatusCode.OK
                : (int)HttpStatusCode.ServiceUnavailable;

            response.ContentType = _hcSettings.ContentType;
            var bodyBytes = Encoding.UTF8.GetBytes(
                $$"""{"status":"{{result.Status}}"}""");
            await response.OutputStream
                .WriteAsync(bodyBytes, ct)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "{Msg}", _messages.HcRequestFailed);
            response.StatusCode = (int)HttpStatusCode.InternalServerError;
        }
        finally
        {
            response.Close();
        }
    }
}
