using api.Models;
using System.Threading.Tasks;

namespace api.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardResponseDto> GetDashboardDataAsync(string role, string? department, int? year = null, string? filterDepartment = null);
    }
}