using MongoDB.Bson;
using batch.Models.Entities;

namespace batch.Interfaces;

public interface IDataDestructionRepository
{
    Task<int> BulkInsertSafeAsync(
        IEnumerable<DataDestruction> items,
        CancellationToken ct);
    Task<long> UpdateStatusByExpireDateAsync(
        string currentStatus,
        string newStatus,
        string newValidateStatus,
        DateTime expireDateCutoff,
        CancellationToken ct);
}