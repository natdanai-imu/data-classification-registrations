using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using batch.Config;

namespace batch.HealthChecks;

public class MongoHealthCheck : IHealthCheck
{
    private readonly IMongoClient _client;
    private readonly MessagesOptions _messages;
    private readonly HealthCheckSettings _hc;

    public MongoHealthCheck(
        IMongoClient client,
        IOptions<MongoDbSettings> mongoSettings,
        IOptions<MessagesOptions> messages)
    {
        _client = client;
        _messages = messages.Value;
        _hc = mongoSettings.Value.HealthCheck;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken ct = default)
    {
        try
        {
            await _client
                .GetDatabase(_hc.DatabaseName)
                .RunCommandAsync<BsonDocument>(
                    new BsonDocument(_hc.PingCommand, 1),
                    cancellationToken: ct)
                .ConfigureAwait(false);

            return HealthCheckResult.Healthy(_messages.HealthyMessage);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                _messages.UnhealthyMessage, ex);
        }
    }
}
