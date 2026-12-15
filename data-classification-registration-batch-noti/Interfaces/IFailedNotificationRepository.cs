using MongoDB.Bson;

namespace batch.Interfaces;

public interface IFailedNotificationRepository
{
    Task AddAsync(Models.FailedNotification failed, CancellationToken ct);
    Task AddRangeAsync(IEnumerable<Models.FailedNotification> failedItems, CancellationToken ct);
    Task<List<Models.FailedNotification>> GetUnreviewedAsync(CancellationToken ct);
    Task MarkReviewedAsync(ObjectId id, CancellationToken ct);
}
