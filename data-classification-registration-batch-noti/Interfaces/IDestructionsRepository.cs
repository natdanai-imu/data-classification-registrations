using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using batch.Models.Entities;

namespace batch.Interfaces;

public interface IDestructionsRepository
{
    Task<long> GetCountAsync(CancellationToken ct);
    Task<long> GetExpiredCountAsync(DateTime now, CancellationToken ct);
    Task<long> GetExpiringCountAsync(DateTime from, DateTime to, CancellationToken ct);
    Task<List<DataDestruction>> GetPendingNotificationsAsync(DateTime now, List<string>? excludeStatuses, CancellationToken ct);

    /// <summary>
    /// ดึงลิสต์ ObjectId ของ destruction ที่ "ถูกทำลายแล้ว" จาก collection
    /// DeletedDestructions (field ที่ชี้กลับมาคือ DeletedDestructionRefField)
    /// ใช้เพื่อกรองรายการที่ทำลายแล้วออกจากคิวแจ้งเตือน
    /// </summary>
    Task<List<ObjectId>> GetDestroyedIdsAsync(CancellationToken ct);

    Task<bool> MarkScheduleAsProcessingAsync(ObjectId destructionId, DateTime notificationDate, CancellationToken ct);

    Task BulkMarkAsSentAsync(
        IReadOnlyList<(ObjectId destructionId, DateTime notificationDate, DateTime sentDate)> items,
        CancellationToken ct);

    Task BulkRevertProcessingAsync(
        IReadOnlyList<(ObjectId destructionId, DateTime notificationDate)> items,
        CancellationToken ct);
}
