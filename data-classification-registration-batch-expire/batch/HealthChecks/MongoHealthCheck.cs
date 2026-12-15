using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using batch.Config;

namespace batch.HealthChecks;

public class MongoHealthCheck : IHealthCheck
{
    private readonly IMongoClient _client;
    private readonly string _dbName;
    private readonly HealthCheckSettings _hc;
    private readonly ErrorMessagesOptions _errors;

    public MongoHealthCheck(
        IMongoClient client,
        IOptions<MongoDbSettings> settings,
        IOptions<BatchSettings> batchSettings)
    {
        _client = client;
        _dbName = settings.Value.DatabaseName;
        _hc = settings.Value.HealthCheck;
        _errors = batchSettings.Value.ErrorMessages;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken ct = default)
    {
        try
        {
            var db = _client.GetDatabase(_dbName);
            var result = await db.RunCommandAsync<BsonDocument>(
                new BsonDocument(_hc.PingCommand, 1),
                cancellationToken: ct);

            var ok = result?[_hc.OkField]?.AsDouble == 1.0;
            return ok
                ? HealthCheckResult.Healthy(_errors.MongoPingOk)
                : HealthCheckResult.Unhealthy(_errors.MongoPingNonOk);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                _errors.MongoPingFailed.Replace("{ErrorMessage}", ex.Message));
        }
    }
}