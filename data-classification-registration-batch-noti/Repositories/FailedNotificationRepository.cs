using batch.Interfaces;
using batch.Models;
using batch.Config;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace batch.Repositories;

public class FailedNotificationRepository : IFailedNotificationRepository
{
    private readonly IMongoCollection<FailedNotification> _collection;

    public FailedNotificationRepository(
        IMongoClient client,
        IOptions<MongoDbSettings> settings)
    {
        var db = client.GetDatabase(settings.Value.DatabaseName);
        _collection = db.GetCollection<FailedNotification>(
            settings.Value.CollectionNames.FailedNotifications);
    }

    public async Task AddAsync(FailedNotification failed, CancellationToken ct)
    {
        await _collection.InsertOneAsync(failed, cancellationToken: ct);
    }

    public async Task AddRangeAsync(
        IEnumerable<FailedNotification> failedItems, CancellationToken ct)
    {
        var items = failedItems as IReadOnlyList<FailedNotification>
            ?? failedItems.ToList();

        if (items.Count == 0) return;

        await _collection.InsertManyAsync(items, cancellationToken: ct);
    }

    public async Task<List<FailedNotification>> GetUnreviewedAsync(CancellationToken ct)
    {
        return await _collection
            .Find(f => !f.IsReviewed)
            .SortByDescending(f => f.FailedAt)
            .ToListAsync(ct);
    }

    public async Task MarkReviewedAsync(ObjectId id, CancellationToken ct)
    {
        await _collection.UpdateOneAsync(
            Builders<FailedNotification>.Filter.Eq(f => f.Id, id),
            Builders<FailedNotification>.Update.Set(f => f.IsReviewed, true),
            cancellationToken: ct);
    }
}
