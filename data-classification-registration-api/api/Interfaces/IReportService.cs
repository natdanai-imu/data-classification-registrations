using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using api.Models;

namespace api.Interfaces
{
    public interface IReportService
    {
        // Activity Log Report
        Task<List<ActivityLogItemDto>> GetActivityLogReportAsync(DateTime? startDate, DateTime? endDate, string? user, string? activity, string? result, string? department = null, int? pageNumber = null, int? pageSize = null);

        // Data Classification Progress Report (EDO Only)
        Task<DataClassProgressReportDto> GetDataClassificationProgressReportAsync(int? year, string? l1);

        // Data Destruction Progress Report
        Task<DataDestructionProgressReportDto> GetDataDestructionProgressReportAsync(int? year, string? l1);

        // Overdue Destruction Report
        Task<List<OverdueDestructionReportDto>> GetOverdueDestructionReportAsync(string? bu, int? year = null, int? month = null, string? status = null);

        // Missing Evidence Report
        Task<List<MissingEvidenceReportDto>> GetMissingEvidenceReportAsync(string? bu, int? year = null, int? month = null, string? status = null);

        // Audit Log Report
        Task<List<SecurityAuditLogReportDto>> GetAuditLogReportAsync(DateTime? startDate, DateTime? endDate, string? user, string? severity, string? action = null, int? pageNumber = null, int? pageSize = null);
    }
}
