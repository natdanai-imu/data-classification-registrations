using batch.Interfaces;
using batch.Models.Entities;
using batch.Config;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace batch.Repositories;

public class DestructionsRepository : IDestructionsRepository
{
    private readonly IMongoCollection<DataDestruction> _collection;
    private readonly IMongoCollection<BsonDocument> _deletedCollection;
    private readonly ScheduleFields _fields;
    private readonly string _settingsDeletedRefField;

    public DestructionsRepository(
        IMongoClient client,
        IOptions<MongoDbSettings> settings)
    {
        _fields = settings.Value.ScheduleFields;
        _settingsDeletedRefField = settings.Value.CollectionNames.DeletedDestructionRefField
            ?? "destructionId";
        var db = client.GetDatabase(settings.Value.DatabaseName);
        _collection = db.GetCollection<DataDestruction>(settings.Value.CollectionNames.Destructions);
        _deletedCollection = db.GetCollection<BsonDocument>(settings.Value.CollectionNames.DeletedDestructions);
    }

    public async Task<long> GetCountAsync(CancellationToken ct)
        => await _collection.CountDocumentsAsync(Builders<DataDestruction>.Filter.Empty, cancellationToken: ct);

    public async Task<long> GetExpiredCountAsync(DateTime now, CancellationToken ct)
    {
        var filter = Builders<DataDestruction>.Filter.Lt(d => d.ExpireDate, now);
        return await _collection.CountDocumentsAsync(filter, cancellationToken: ct);
    }

    public async Task<long> GetExpiringCountAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        var filter = Builders<DataDestruction>.Filter.And(
            Builders<DataDestruction>.Filter.Gte(d => d.ExpireDate, from),
            Builders<DataDestruction>.Filter.Lte(d => d.ExpireDate, to));
        return await _collection.CountDocumentsAsync(filter, cancellationToken: ct);
    }

    public async Task<List<DataDestruction>> GetPendingNotificationsAsync(
        DateTime now, List<string>? excludeStatuses, CancellationToken ct)
    {
        var filter = Builders<DataDestruction>.Filter.ElemMatch(
            d => d.NotificationSchedules,
            s => s.NotificationDate <= now && !s.IsSent && !s.IsProcessing);

        if (excludeStatuses is { Count: > 0 })
            filter &= Builders<DataDestruction>.Filter.Nin(d => d.Status, excludeStatuses);

        // กรองรายการที่ "ถูกทำลายแล้ว" ออก (อยู่ใน deleted_destructions)
        var destroyedIds = await GetDestroyedIdsAsync(ct);
        if (destroyedIds.Count > 0)
            filter &= Builders<DataDestruction>.Filter.Nin(d => d.Id, destroyedIds);

        return await _collection.Find(filter).ToListAsync(ct);
    }

    public async Task<List<ObjectId>> GetDestroyedIdsAsync(CancellationToken ct)
    {
        var refField = _settingsDeletedRefField;
        var ids = new List<ObjectId>();

        using var cursor = await _deletedCollection
            .Find(Builders<BsonDocument>.Filter.Empty)
            .Project(Builders<BsonDocument>.Projection.Include(refField))
            .ToCursorAsync(ct);

        while (await cursor.MoveNextAsync(ct))
        {
            foreach (var doc in cursor.Current)
            {
                if (!doc.TryGetValue(refField, out var val) || val.IsBsonNull)
                    continue;

                // กรณี 1: เก็บเป็น ObjectId ตรงๆ
                if (val.IsObjectId)
                {
                    ids.Add(val.AsObjectId);
                }
                // กรณี 2: เก็บเป็น string (ข้อมูลจริงคือแบบนี้)
                else if (val.BsonType == BsonType.String)
                {
                    var s = val.AsString;
                    if (ObjectId.TryParse(s, out var oid))
                        ids.Add(oid);
                    // ถ้าแปลงไม่ได้ ข้าม (ค่าเสียหาย)
                }
            }
        }

        return ids;
    }


    public async Task<bool> MarkScheduleAsProcessingAsync(
        ObjectId destructionId, DateTime notificationDate, CancellationToken ct)
    {
        var filter = Builders<DataDestruction>.Filter.And(
            Builders<DataDestruction>.Filter.Eq(x => x.Id, destructionId),
            Builders<DataDestruction>.Filter.ElemMatch(x => x.NotificationSchedules,
                s => s.NotificationDate == notificationDate && !s.IsSent && !s.IsProcessing));

        var update = Builders<DataDestruction>.Update
            .Set($"{_fields.ArrayPath}.$.{_fields.IsProcessingField}", true);

        var result = await _collection.UpdateOneAsync(filter, update, cancellationToken: ct);
        return result.ModifiedCount > 0;
    }

    public async Task BulkMarkAsSentAsync(
        IReadOnlyList<(ObjectId destructionId, DateTime notificationDate, DateTime sentDate)> items,
        CancellationToken ct)
    {
        if (items.Count == 0) return;

        var writes = new List<WriteModel<DataDestruction>>(items.Count);
        foreach (var (id, notiDate, sentDate) in items)
        {
            var filter = Builders<DataDestruction>.Filter.And(
                Builders<DataDestruction>.Filter.Eq(x => x.Id, id),
                Builders<DataDestruction>.Filter.ElemMatch(x => x.NotificationSchedules,
                    s => s.NotificationDate == notiDate && s.IsProcessing && !s.IsSent));

            var update = Builders<DataDestruction>.Update
                .Set($"{_fields.ArrayPath}.$.{_fields.IsSentField}", true)
                .Set($"{_fields.ArrayPath}.$.{_fields.SentDateField}", sentDate)
                .Set($"{_fields.ArrayPath}.$.{_fields.IsProcessingField}", false);

            writes.Add(new UpdateOneModel<DataDestruction>(filter, update));
        }

        await _collection.BulkWriteAsync(writes, new BulkWriteOptions
        {
            IsOrdered = false
        }, ct);
    }

    public async Task BulkRevertProcessingAsync(
        IReadOnlyList<(ObjectId destructionId, DateTime notificationDate)> items,
        CancellationToken ct)
    {
        if (items.Count == 0) return;

        var writes = new List<WriteModel<DataDestruction>>(items.Count);
        foreach (var (id, notiDate) in items)
        {
            var filter = Builders<DataDestruction>.Filter.And(
                Builders<DataDestruction>.Filter.Eq(x => x.Id, id),
                Builders<DataDestruction>.Filter.ElemMatch(x => x.NotificationSchedules,
                    s => s.NotificationDate == notiDate && s.IsProcessing));

            var update = Builders<DataDestruction>.Update
                .Set($"{_fields.ArrayPath}.$.{_fields.IsProcessingField}", false);

            writes.Add(new UpdateOneModel<DataDestruction>(filter, update));
        }

        await _collection.BulkWriteAsync(writes, new BulkWriteOptions
        {
            IsOrdered = false
        }, ct);
    }
}
