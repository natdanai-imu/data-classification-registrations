using System.Collections.Generic;
using System.Threading.Tasks;
using api.Models.Responses;

namespace api.Interfaces;

public interface IMasterService
{
    Task<IEnumerable<string>> GetRegistrationStatusesAsync();
    Task<IEnumerable<string>> GetDestructionCyclesAsync();
    Task<IEnumerable<string>> GetDestructionRoundsAsync();
    Task<IEnumerable<string>> GetDocumentTypesAsync();
    Task<IEnumerable<string>> GetClassificationLevelsAsync();
    Task<IEnumerable<string>> GetClassificationReasonsAsync();
    Task<IEnumerable<string>> GetDataRolesAsync();
    Task<IEnumerable<string>> GetStorageTypesAsync();
    Task<IEnumerable<string>> GetSystemsAsync();
    Task<IEnumerable<string>> GetDestructionBatchStatusesAsync();
    Task<IEnumerable<string>> GetDestructionStatusesAsync();
    Task<IEnumerable<string>> GetMonthsAsync();
    Task<IEnumerable<string>> GetUserRolesAsync();
    Task<string> GetExcelTargetSheetNameAsync();
    Task<Dictionary<string, string>> GetExcelRegistrationMapAsync();
    Task<IEnumerable<string>> GetDropdownOptionsByKeyAsync(string key, string[] fallback);
    Task<IEnumerable<string>> GetExcelTemplateOrderedHeadersAsync();
    Task<IEnumerable<string>> GetStandardAnswersAsync();
    Task<IEnumerable<string>> GetYearsAsync();
    Task<List<DepartmentTreeResponse>> GetDepartmentTreeAsync(string? level, string? department);
}