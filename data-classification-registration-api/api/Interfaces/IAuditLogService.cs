using api.Models;
using System.Threading.Tasks;

namespace api.Interfaces
{
    public interface IAuditLogService
    {
        Task LogActivityAsync(
            string assetId, 
            string oldValue, 
            string newValue, 
            string user, 
            string activity, 
            string pageFunction, 
            string resultStatus, 
            string remark, 
            string? department = "",
            MongoDB.Bson.BsonDocument? snapshotData = null
        );


        object GetActivityLogReport(QueryParameters query);
        object GetAuditLogReport(QueryParameters query);
        bool PurgeExpiredLogs();
        Task LogSecurityAuditAsync(string user, string action, string resource, string result, string severity, string notes);
        Task<List<ActivityLogReportDto>> GetActivityLogReportAsync(DateTime? startDate, DateTime? endDate);
    }
}