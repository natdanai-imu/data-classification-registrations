using System.Threading.Tasks;

namespace api.Interfaces
{
    public interface IActivityLogService
    {
        Task LogActivityAsync(string dataId, string actionBy, string actionName, string moduleName, string status, string description, string remark = "-", string? targetDepartment = null);
    }
}