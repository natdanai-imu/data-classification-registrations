using System.Runtime.CompilerServices;
using batch.Interfaces;
using batch.Models.Entities;
using batch.Config;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace batch.Repositories;

public class DataRegistrationRepository : IDataRegistrationRepository
{
    private readonly IMongoCollection<DataRegistration> _registrations;
    private readonly string _approvedStatus;
    private readonly int _batchSize;

    public DataRegistrationRepository(
        IMongoClient client,
        IOptions<MongoDbSettings> mongoSettings,
        IOptionsMonitor<BatchSettings> batchSettings)
    {
        var s = mongoSettings.Value;

        _registrations =
            client.GetDatabase(s.DatabaseName)
                .GetCollection<DataRegistration>(
                    s.CollectionNames.Registrations);

        _approvedStatus = batchSettings.CurrentValue.ApprovedStatus;
        _batchSize = Math.Max(1, batchSettings.CurrentValue.BatchInsertSize);
    }

    public async Task<long> GetValidApprovedCountAsync(
        CancellationToken ct)
    {
        return await _registrations.CountDocumentsAsync(
            GetValidApprovedFilter(),
            cancellationToken: ct);
    }

    public async IAsyncEnumerable<DataRegistration>
        StreamValidApprovedRegistrationsAsync(
            [EnumeratorCancellation] CancellationToken ct)
    {
        var projection =
            Builders<DataRegistration>.Projection
                .Include(x => x.Id)
                .Include(x => x.DocumentDate)
                .Include(x => x.RetentionPeriodHardCopy)
                .Include(x => x.RetentionPeriodElectronic)
                .Include(x => x.DocumentName)
                .Include(x => x.Department)
                .Include(x => x.MakerCode)
                .Include(x => x.MakerName)
                .Include(x => x.DocumentType)
                .Include(x => x.RopaId)
                        .Include(x => x.DestructionPeriodHardMonths)
                .Include(x => x.DestructionPeriodElecMonths);

        var options = new FindOptions<DataRegistration, DataRegistration>
        {
            BatchSize = _batchSize,
            Projection = projection
        };

        using var cursor =
            await _registrations
                .FindAsync(
                    GetValidApprovedFilter(),
                    options,
                    ct);

        while (await cursor.MoveNextAsync(ct))
        {
            foreach (var doc in cursor.Current)
            {
                yield return doc;
            }
        }
    }

    private FilterDefinition<DataRegistration> GetValidApprovedFilter()
    {
        // ต้องมี retention period และ destruction period อย่างน้อยหนึ่งประเภท
        var hardCopyValid = Builders<DataRegistration>.Filter.And(
            Builders<DataRegistration>.Filter.Gt(x => x.RetentionPeriodHardCopy, 0),
            Builders<DataRegistration>.Filter.Gt(x => x.DestructionPeriodHardMonths, 0)
        );

        var electronicValid = Builders<DataRegistration>.Filter.And(
            Builders<DataRegistration>.Filter.Gt(x => x.RetentionPeriodElectronic, 0),
            Builders<DataRegistration>.Filter.Gt(x => x.DestructionPeriodElecMonths, 0)
        );

        return Builders<DataRegistration>.Filter.And(
            Builders<DataRegistration>.Filter.Eq(x => x.ValidateStatus, _approvedStatus),
            Builders<DataRegistration>.Filter.Type(x => x.DocumentDate, BsonType.DateTime),
            Builders<DataRegistration>.Filter.Or(hardCopyValid, electronicValid)
        );
    }
}
