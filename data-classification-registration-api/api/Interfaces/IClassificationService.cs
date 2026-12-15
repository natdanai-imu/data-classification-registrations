using api.Models;

namespace api.Interfaces
{
    public interface IClassificationService
    {
        object GetPendingFiles(string? department = null, int? pageNumber = null, int? pageSize = null);
        bool UpdateClassification(string id, string level);
        bool ApproveClassification(string id, string approverName, string approverRole);
        bool RejectClassification(string id, string approverName, string approverRole, string rejectReason);
        bool ReturnToMaker(string id, string approverName, string returnReason);
    }
}