using api.Models;
using System.Threading.Tasks;

namespace api.Interfaces
{
    public interface IRegistrationService
    {
        Task<string> SendToCheckerAndNotiById(string id, string makerName);
        List<DataClassInfo> SearchRegistrations(QueryParameters queryParams);
        DataClassObjectDetail? GetRegistrationById(string id);
        object GetPagedRegistrations(QueryParameters query);
        Task<object> DeleteRegistration(string id);
        Task<DataRegistration?> SaveFormRegistration(DataRegistrationDtos input);
        Task<string> ExecuteExcelImport(object file, string owner);
        Task<bool> UpdateData(DataRegistrationUpdateDto input);
        Task<bool> DeleteData(string id);
        byte[] GenerateExcelReport();
        Task<object> ProcessWorkflowActionAsync(string id, string actionType, string remark, string actionBy);
        Task<BulkImportResponse> ProcessBulkImport(BulkImportRequest request);
        Task<bool> RejectRegistration(string id, string approverName, string approverRole, string rejectReason);
        Task<bool> ReturnToMaker(string id, string approverName, string approverRole, string returnReason);
        Task<bool> SubmitToChecker(string id, string makerName);
        Task<bool> CheckerApproveRegistration(string id, string approverName);
        Task<bool> BuHeadApproveRegistration(string id, string approverName);
        List<DataClassInfo> GetViewInbox(string? checkCode, string? buHeadCode, string? status);
        DataClassInfo? GetByDataClassId(string dataClassId);
        Task<int> CloneDataMultipleAsync(List<string> sourceIds, int targetYear, string currentUser);
        Task<List<object>> GetRegistrationHistoryAsync(string documentId);
    }
}