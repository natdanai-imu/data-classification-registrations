using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Interfaces;
using MongoDB.Bson;
using MongoDB.Driver;
using api.Models.Responses;
using Microsoft.Extensions.Logging;

namespace api.Services;

public class MasterService : IMasterService
{
    private readonly IMongoCollection<BsonDocument> _statusCollection;
    private readonly IDepartmentRepository _departmentRepo;
    private readonly IMongoCollection<BsonDocument> _constantCollection;
    private readonly IMongoCollection<BsonDocument> _dropdownCollection;
    private readonly IMongoCollection<BsonDocument> _mappingCollection;
    private readonly ILogger<MasterService> _logger;

    public MasterService(IMongoDatabase database, IDepartmentRepository departmentRepo, ILogger<MasterService> logger)
    {
        _statusCollection = database.GetCollection<BsonDocument>("workflow_status_configs");
        _constantCollection = database.GetCollection<BsonDocument>("system_constant_settings");
        _dropdownCollection = database.GetCollection<BsonDocument>("form_dropdown_options");
        _mappingCollection = database.GetCollection<BsonDocument>("excel_template_mappings");
        _departmentRepo = departmentRepo;
        _logger = logger;
    }

    private async Task<List<string>> GetDropdownValuesAsync(string key, List<string> fallback)
    {
        try
        {
            var filter = Builders<BsonDocument>.Filter.Eq("key", key);
            var doc = await _dropdownCollection.Find(filter).FirstOrDefaultAsync();
            if (doc != null && doc.Contains("value"))
            {
                var valArray = doc["value"].AsBsonArray;
                var activeOptions = new List<string>();

                foreach (var item in valArray)
                {
                    if (item.IsBsonDocument)
                    {
                        var obj = item.AsBsonDocument;
                        if (obj.Contains("isActive") && obj["isActive"].AsBoolean == true && obj.Contains("label"))
                        {
                            activeOptions.Add(obj["label"].AsString);
                        }
                    }
                    else if (item.IsString)
                    {
                        activeOptions.Add(item.AsString);
                    }
                }
                return activeOptions;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[MasterService Error] Dropdown {Key}", key);
        }
        return fallback;
    }

    public async Task<IEnumerable<string>> GetRegistrationStatusesAsync()
    {
        try
        {
            var filter = Builders<BsonDocument>.Filter.Eq("category", "WorkflowStatuses");
            var docs = await _statusCollection.Find(filter).ToListAsync();
            if (docs != null && docs.Any())
            {
                return docs.Select(doc =>
                {
                    string keyStr = doc.GetValue("key")?.ToString() ?? "";
                    return keyStr.StartsWith("Status_") ? keyStr.Replace("Status_", "") : keyStr;
                }).ToList();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[MasterService Error] RegistrationStatuses");
        }
        return Enumerable.Empty<string>();
    }

    public async Task<IEnumerable<string>> GetDestructionStatusesAsync()
    {
        try
        {
            var filter = Builders<BsonDocument>.Filter.Eq("category", "WorkflowStatuses");
            var docs = await _statusCollection.Find(filter).ToListAsync();

            if (docs != null && docs.Any())
            {
                return docs
                    .Select(doc => doc.GetValue("key")?.ToString() ?? "")
                    .Where(keyStr => keyStr.StartsWith("Status_DS"))
                    .Select(keyStr => keyStr.Replace("Status_", ""))
                    .ToList();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[MasterService Error] DestructionStatuses");
        }

        return Enumerable.Empty<string>();
    }

    public async Task<IEnumerable<string>> GetDestructionCyclesAsync()
    {
        return await GetDropdownValuesAsync("Options_DestructionCycles", new List<string>());
    }

    public async Task<IEnumerable<string>> GetDestructionRoundsAsync()
    {
        return await GetDropdownValuesAsync("Options_DestructionRounds", new List<string>());
    }

    public async Task<IEnumerable<string>> GetDocumentTypesAsync()
    {
        return await GetDropdownValuesAsync("Options_DocumentTypes", new List<string>());
    }

    public async Task<IEnumerable<string>> GetClassificationLevelsAsync()
    {
        return await GetDropdownValuesAsync("Options_ClassificationLevels", new List<string>());
    }

    public async Task<IEnumerable<string>> GetClassificationReasonsAsync()
    {
        return await GetDropdownValuesAsync("Options_ClassificationReasons", new List<string>());
    }

    public async Task<IEnumerable<string>> GetDataRolesAsync()
    {
        return await GetDropdownValuesAsync("Options_DataRoles", new List<string>());
    }

    public async Task<IEnumerable<string>> GetStandardAnswersAsync()
    {
        return await GetDropdownValuesAsync("Options_StandardAnswers", new List<string>());
    }

    public async Task<IEnumerable<string>> GetStorageTypesAsync()
    {
        return await GetDropdownValuesAsync("Options_StorageTypes", new List<string>());
    }

    public async Task<IEnumerable<string>> GetSystemsAsync()
    {
        return await GetDropdownValuesAsync("Options_Systems", new List<string>());
    }

    public async Task<IEnumerable<string>> GetDestructionBatchStatusesAsync()
    {
        // แยก Key ออกมาเป็น "Options_DestructionBatchStatuses" เพื่อไม่ให้ชนกับ Options_DestructionStatuses เดิม
        return await GetDropdownValuesAsync("Options_DestructionBatchStatuses", new List<string>());
    }

    public async Task<IEnumerable<string>> GetYearsAsync()
    {
        return await GetDropdownValuesAsync("Options_Years", new List<string>());
    }

    public async Task<IEnumerable<string>> GetMonthsAsync()
    {
        return await GetDropdownValuesAsync("Options_Months", new List<string>());
    }

    public async Task<IEnumerable<string>> GetUserRolesAsync()
    {
        return await GetDropdownValuesAsync("Options_UserRoles", new List<string>());
    }

    public async Task<string> GetExcelTargetSheetNameAsync()
    {
        try
        {
            var filter = Builders<BsonDocument>.Filter.Eq("key", "TargetSheetName");
            var doc = await _mappingCollection.Find(filter).FirstOrDefaultAsync();
            if (doc != null && doc.Contains("value"))
            {
                return doc["value"].ToString()!;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[MasterService Error] TargetSheetName");
        }
        return "Data Inventory";
    }

    public async Task<Dictionary<string, string>> GetExcelRegistrationMapAsync()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var docs = await _mappingCollection.Find(Builders<BsonDocument>.Filter.Empty).ToListAsync();
            foreach (var doc in docs)
            {
                string key = doc.GetValue("key").ToString()!;
                if (key.Equals("TargetSheetName", StringComparison.OrdinalIgnoreCase)) continue;

                string val = doc.GetValue("value").ToString()!;
                map[key] = val;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[MasterService Error] GetExcelRegistrationMapAsync");
        }
        return map;
    }

    public async Task<IEnumerable<string>> GetExcelTemplateOrderedHeadersAsync()
    {
        var headers = new List<string>();
        try
        {
            var sort = Builders<BsonDocument>.Sort.Ascending("_id");
            var docs = await _mappingCollection.Find(Builders<BsonDocument>.Filter.Empty).Sort(sort).ToListAsync();
            foreach (var doc in docs)
            {
                string key = doc.GetValue("key").ToString()!;
                if (key.Equals("TargetSheetName", StringComparison.OrdinalIgnoreCase)) continue;
                string val = doc.GetValue("value").ToString()!;
                if (!string.IsNullOrEmpty(val))
                    headers.Add(val);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[MasterService Error] GetExcelTemplateOrderedHeadersAsync");
        }
        return headers;
    }

    public async Task<IEnumerable<string>> GetDropdownOptionsByKeyAsync(string key, string[] fallback)
    {
        return await GetDropdownValuesAsync(key, fallback.ToList());
    }

    public async Task<List<DepartmentTreeResponse>> GetDepartmentTreeAsync(string? level, string? department)
    {
        var allItems = await _departmentRepo.GetActiveDepartmentsByCriteriaAsync(level, department);
        var nodeLookup = new Dictionary<string, DepartmentTreeResponse>();
        var rootNodes = new List<DepartmentTreeResponse>();

        foreach (var item in allItems)
        {
            if (string.IsNullOrEmpty(item.DepartmentCode)) continue;

            nodeLookup[item.DepartmentCode] = new DepartmentTreeResponse
            {
                Id = item.Id,
                DepartmentCode = item.DepartmentCode,
                DepartmentNameTh = item.DepartmentNameTh,
                Level = item.Level,
                AssetPrefix = item.AssetPrefix ?? "",
                Children = new List<DepartmentTreeResponse>()
            };
        }

        foreach (var item in allItems)
        {
            if (string.IsNullOrEmpty(item.DepartmentCode)) continue;

            var currentNode = nodeLookup[item.DepartmentCode];

            if (string.IsNullOrEmpty(item.HeadCode) || !nodeLookup.ContainsKey(item.HeadCode))
            {
                rootNodes.Add(currentNode);
            }
            else
            {
                if (nodeLookup.TryGetValue(item.HeadCode, out var parentNode))
                {
                    parentNode.Children.Add(currentNode);
                }
            }
        }

        return rootNodes;
    }
}