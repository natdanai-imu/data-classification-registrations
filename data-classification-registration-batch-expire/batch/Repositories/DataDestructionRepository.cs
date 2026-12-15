using batch.Interfaces;
using batch.Models.Entities;
using batch.Config;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace batch.Repositories;

public class DataDestructionRepository : IDataDestructionRepository
{
    private readonly IMongoCollection<DataDestruction> _collection;
    private readonly int _batchInsertSize;

    public DataDestructionRepository(
        IMongoClient client,
        IOptions<MongoDbSettings> mongoSettings,
        IOptionsMonitor<BatchSettings> batchSettings)
    {
        var s = mongoSettings.Value;

        _collection =
            client.GetDatabase(s.DatabaseName)
                .GetCollection<DataDestruction>(
                    s.CollectionNames.Destructions);

        _batchInsertSize = Math.Max(1, batchSettings.CurrentValue.BatchInsertSize);
    }

    
    public async Task<int> BulkInsertSafeAsync(
        IEnumerable<DataDestruction> items,
        CancellationToken ct)
    {
        var list = items as List<DataDestruction> ?? items?.ToList() ?? new List<DataDestruction>();

        if (list.Count == 0)
            return 0;

        var batchSize = _batchInsertSize;
        var rejectedTotal = 0;

        for (var i = 0; i < list.Count; i += batchSize)
        {
            ct.ThrowIfCancellationRequested();

            var chunk =
                list.GetRange(
                    i,
                    Math.Min(batchSize, list.Count - i));

            try
            {
                await _collection.InsertManyAsync(
                    chunk,
                    new InsertManyOptions
                    {
                        IsOrdered = false
                    },
                    ct);
            }
            catch (MongoBulkWriteException<DataDestruction> ex)
            {
                var criticalErrors =
                    ex.WriteErrors?
                        .Where(x =>
                            x.Category !=
                            ServerErrorCategory.DuplicateKey)
                        .ToList();

                if (criticalErrors is { Count: > 0 })
                    throw;

                
                
                rejectedTotal += ex.WriteErrors?.Count ?? 0;
            }
        }

        return rejectedTotal;
    }

    
    public async Task<long> UpdateStatusByExpireDateAsync(
        string currentStatus,
        string newStatus,
        string newValidateStatus,
        DateTime expireDateCutoff,
        CancellationToken ct)
    {
        var filter =
            Builders<DataDestruction>
                .Filter
                .Eq(x => x.Status, currentStatus)
            & Builders<DataDestruction>
                .Filter
                .Lte(x => x.ExpireDate, expireDateCutoff);

        var update =
            Builders<DataDestruction>
                .Update
                .Set(x => x.Status, newStatus)
                .Set(x => x.ValidateStatus, newValidateStatus);

        var result =
            await _collection.UpdateManyAsync(
                filter,
                update,
                cancellationToken: ct);

        return result.ModifiedCount;
    }
}