using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using api.Interfaces;
using api.Models;
using api.Models.datadestruction;
using MongoDB.Bson;
using MongoDB.Driver;

namespace api.Services
{
    public class ReportService : IReportService
    {
        private readonly IMongoCollection<BsonDocument> _activityLogCollection;
        private readonly IMongoCollection<AuditLog> _auditLogCollection;
        private readonly IMongoCollection<DataRegistration> _registrationCollection;
        private readonly IMongoCollection<BsonDocument> _destructionScheduleCollection;
        private readonly IMongoCollection<BsonDocument> _evidenceCollection;
        private readonly IMongoCollection<BsonDocument> _departmentCollection;
        private readonly ILogger<ReportService> _logger;

        public ReportService(IMongoDatabase database, ILogger<ReportService> logger)
        {
            _activityLogCollection = database.GetCollection<BsonDocument>("activityLogs");
            _auditLogCollection = database.GetCollection<AuditLog>("audit_logs");
            _registrationCollection = database.GetCollection<DataRegistration>("registrations");
            _destructionScheduleCollection = database.GetCollection<BsonDocument>("destructions");
            _evidenceCollection = database.GetCollection<BsonDocument>("evidences");
            _departmentCollection = database.GetCollection<BsonDocument>("department_level");
            _logger = logger;
        }

        // === Helper: Resolve department code L/L/L/L hierarchy from department_level ===
        private async Task<Dictionary<string, (string L1, string L2, string L3, string L4)>> BuildDepartmentHierarchyMapAsync()
        {
            var allDepts = await _departmentCollection.Find(Builders<BsonDocument>.Filter.Empty).ToListAsync();
            var deptByCode = allDepts.ToDictionary(
                d => d.Contains("code") ? d["code"].AsString : "",
                d => d,
                StringComparer.OrdinalIgnoreCase
            );

            var result = new Dictionary<string, (string L1, string L2, string L3, string L4)>(StringComparer.OrdinalIgnoreCase);

            foreach (var dept in allDepts)
            {
                string code = dept.Contains("code") ? dept["code"].AsString : "";
                string name = dept.Contains("name") ? dept["name"].AsString : code;
                string level = dept.Contains("level") ? dept["level"].AsString : "";

                if (string.IsNullOrEmpty(code)) continue;

                // Traverse up from current department to find L, L, L, L
                string l1 = "-", l2 = "-", l3 = "-", l4 = "-";

                // Set current level
                switch (level.ToUpper())
                {
                    case "L1": l1 = name; break;
                    case "L2": l2 = name; break;
                    case "L3": l3 = name; break;
                    case "L4": l4 = name; break;
                }

                // Walk up the hierarchy using headCode
                string currentCode = code;
                int safety = 10;
                while (safety-- > 0)
                {
                    if (!deptByCode.TryGetValue(currentCode, out var currentDoc)) break;

                    string curLevel = currentDoc.Contains("level") ? currentDoc["level"].AsString : "";
                    string curName = currentDoc.Contains("name") ? currentDoc["name"].AsString : currentCode;
                    string headCode = currentDoc.Contains("headCode") ? currentDoc["headCode"].AsString : "";

                    switch (curLevel.ToUpper())
                    {
                        case "L1": l1 = curName; break;
                        case "L2": l2 = curName; break;
                        case "L3": l3 = curName; break;
                        case "L4": l4 = curName; break;
                    }

                    if (string.IsNullOrEmpty(headCode) || string.Equals(curLevel, "L1", StringComparison.OrdinalIgnoreCase))
                        break;

                    currentCode = headCode;
                }

                result[code] = (l1, l2, l3, l4);
            }

            return result;
        }

        // Activity Log Report
        public async Task<List<ActivityLogItemDto>> GetActivityLogReportAsync(DateTime? startDate, DateTime? endDate, string? user, string? activity, string? result, string? department = null, int? pageNumber = null, int? pageSize = null)
        {
            var filterBuilder = Builders<BsonDocument>.Filter;
            var filter = filterBuilder.Empty;

            if (startDate.HasValue)
                filter &= filterBuilder.Gte("timestamp", startDate.Value.Date);
            if (endDate.HasValue)
                filter &= filterBuilder.Lte("timestamp", endDate.Value.Date.AddDays(1).AddTicks(-1));
            if (!string.IsNullOrWhiteSpace(user))
                filter &= filterBuilder.Regex("user", new BsonRegularExpression(user.Trim(), "i"));
            if (!string.IsNullOrWhiteSpace(activity))
                filter &= filterBuilder.Regex("activity", new BsonRegularExpression(activity.Trim(), "i"));
            if (!string.IsNullOrWhiteSpace(result))
                filter &= filterBuilder.Regex("result", new BsonRegularExpression(result.Trim(), "i"));
            if (!string.IsNullOrWhiteSpace(department))
                filter &= filterBuilder.Regex("department", new BsonRegularExpression(department.Trim(), "i"));

            int limit = pageSize.HasValue && pageSize.Value > 0 ? pageSize.Value : 500;
            int skip = pageNumber.HasValue && pageNumber.Value > 1 ? (pageNumber.Value - 1) * limit : 0;

            var docs = await _activityLogCollection.Find(filter)
                .Sort(Builders<BsonDocument>.Sort.Descending("timestamp"))
                .Skip(skip)
                .Limit(limit)
                .ToListAsync();

            return docs.Select(d => new ActivityLogItemDto
            {
                AssetId = d.Contains("assetId") ? d["assetId"].ToString()! : "-",
                OldValue = d.Contains("oldValue") ? d["oldValue"].ToString()! : "-",
                NewValue = d.Contains("newValue") ? d["newValue"].ToString()! : "-",
                Date = d.Contains("timestamp") ? d["timestamp"].ToUniversalTime() : DateTime.UtcNow,
                User = d.Contains("user") ? d["user"].ToString()! : "-",
                Activity = d.Contains("activity") ? d["activity"].ToString()! : "-",
                PageFunction = d.Contains("pageFunction") ? d["pageFunction"].ToString()! : "-",
                Result = d.Contains("result") ? d["result"].ToString()! : "-",
                Remark = d.Contains("remark") ? d["remark"].ToString()! : "-"
            }).ToList();
        }

        // Data Classification Progress Report (EDO Only)
        public async Task<DataClassProgressReportDto> GetDataClassificationProgressReportAsync(int? year, string? l1)
        {
            var resultDto = new DataClassProgressReportDto();
            var deptMap = await BuildDepartmentHierarchyMapAsync();

            var filterBuilder = Builders<DataRegistration>.Filter;
            var filter = filterBuilder.Empty;

            if (year.HasValue && year.Value > 0)
                filter &= filterBuilder.Eq(x => x.year, year.Value);

            var allRegs = await _registrationCollection.Find(filter).Limit(50000).ToListAsync();

            var mappedRegs = allRegs
                .Where(x => !string.IsNullOrWhiteSpace(x.departMent))
                .Select(x =>
                {
                    string rL1 = "-", rL2 = "-", rL3 = "-", rL4 = "-";
                    if (deptMap.TryGetValue(x.departMent!, out var h))
                    {
                        rL1 = !string.IsNullOrWhiteSpace(h.L1) ? h.L1 : "-";
                        rL2 = !string.IsNullOrWhiteSpace(h.L2) ? h.L2 : "-";
                        rL3 = !string.IsNullOrWhiteSpace(h.L3) ? h.L3 : "-";
                        rL4 = !string.IsNullOrWhiteSpace(h.L4) ? h.L4 : "-";
                    }
                    else
                    {
                        rL1 = x.departMent!;
                    }
                    return new { Reg = x, L1 = rL1, L2 = rL2, L3 = rL3, L4 = rL4 };
                })
                .ToList();

            if (!string.IsNullOrWhiteSpace(l1))
            {
                mappedRegs = mappedRegs.Where(r => r.L1.Contains(l1, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            var hierarchyGroups = mappedRegs
                .GroupBy(x => new { x.L1, x.L2, x.L3, x.L4 })
                .ToList();

            var now = DateTime.UtcNow;
            int thYear = now.Year < 2500 ? now.Year + 543 : now.Year;
            string reportDate = $"{now:dd/MM}/{thYear}";

            foreach (var group in hierarchyGroups)
            {
                int total = group.Count();

                int approved = group.Count(x => x.Reg.validateStatus == "BU02" || x.Reg.validateStatus == "Approved");
                double pct = total > 0 ? Math.Round((double)approved / total * 100, 2) : 0;

                resultDto.TableRows.Add(new DataClassProgressRowDto
                {
                    Date = reportDate,
                    L1 = group.Key.L1,
                    L2 = group.Key.L2,
                    L3 = group.Key.L3,
                    L4 = group.Key.L4,
                    PercentComplete = pct,
                    TotalCount = total,
                    ApprovedCount = approved
                });
            }

            resultDto.TableRows = resultDto.TableRows
                .OrderBy(r => r.L1)
                .ThenBy(r => r.L2)
                .ThenBy(r => r.L3)
                .ThenBy(r => r.L4)
                .ToList();

            resultDto.GraphData = resultDto.TableRows
                .GroupBy(r => r.L1)
                .Select(g => new ProgressGraphPointDto
                {
                    Department = g.Key,
                    PercentComplete = g.Sum(r => r.TotalCount) > 0
                        ? Math.Round((double)g.Sum(r => r.ApprovedCount) / g.Sum(r => r.TotalCount) * 100, 2)
                        : 0
                }).ToList();

            return resultDto;
        }

        // Data Destruction Progress Report
        public async Task<DataDestructionProgressReportDto> GetDataDestructionProgressReportAsync(int? year, string? l1)
        {
            var resultDto = new DataDestructionProgressReportDto();
            var deptMap = await BuildDepartmentHierarchyMapAsync();

            var filterBuilder = Builders<BsonDocument>.Filter;
            var filter = filterBuilder.Empty;

            if (year.HasValue && year.Value > 0)
            {
                int ceYear = year.Value > 2500 ? year.Value - 543 : year.Value;
                int beYear = ceYear + 543;
                var yearStart = new DateTime(ceYear, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                var yearEnd = new DateTime(ceYear, 12, 31, 23, 59, 59, DateTimeKind.Utc);

                filter &= filterBuilder.Or(
                    filterBuilder.Eq("year", ceYear),
                    filterBuilder.Eq("year", beYear),
                    filterBuilder.Eq("Year", ceYear),
                    filterBuilder.Eq("Year", beYear),
                    filterBuilder.And(filterBuilder.Gte("createdAt", yearStart), filterBuilder.Lte("createdAt", yearEnd)),
                    filterBuilder.And(filterBuilder.Gte("destructionDate", yearStart), filterBuilder.Lte("destructionDate", yearEnd))
                );
            }

            var allRequests = await _destructionScheduleCollection.Find(filter).Limit(50000).ToListAsync();

            string ExtractDept(BsonDocument doc)
            {
                if (doc.Contains("department") && !doc["department"].IsBsonNull && !string.IsNullOrWhiteSpace(doc["department"].AsString))
                    return doc["department"].AsString.Trim();
                if (doc.Contains("departMent") && !doc["departMent"].IsBsonNull && !string.IsNullOrWhiteSpace(doc["departMent"].AsString))
                    return doc["departMent"].AsString.Trim();
                if (doc.Contains("Department") && !doc["Department"].IsBsonNull && !string.IsNullOrWhiteSpace(doc["Department"].AsString))
                    return doc["Department"].AsString.Trim();
                return "";
            }

            string ExtractExecuted(BsonDocument doc)
            {
                string isExec = "";
                if (doc.Contains("isExecuted") && !doc["isExecuted"].IsBsonNull)
                    isExec = doc["isExecuted"].AsString.Trim();
                else if (doc.Contains("IsExecuted") && !doc["IsExecuted"].IsBsonNull)
                    isExec = doc["IsExecuted"].AsString.Trim();

                if (!string.IsNullOrWhiteSpace(isExec))
                {
                    string lower = isExec.ToLowerInvariant();
                    if (lower == "yes" || lower == "y" || lower == "ใช่" || lower == "1" || lower == "true")
                        return "Yes";
                    if (lower == "no" || lower == "n" || lower == "ไม่ใช่" || lower == "0" || lower == "false")
                        return "No";
                    if (lower == "n/a" || lower == "na" || lower == "ไม่ระบุ" || lower == "-")
                        return "N/A";
                }

                string vs = doc.Contains("validateStatus") && !doc["validateStatus"].IsBsonNull ? doc["validateStatus"].AsString.Trim() : "";
                string st = doc.Contains("status") && !doc["status"].IsBsonNull ? doc["status"].AsString.Trim() : "";

                if (string.Equals(vs, "DESTROYED", StringComparison.OrdinalIgnoreCase) || string.Equals(st, "Destroyed", StringComparison.OrdinalIgnoreCase))
                    return "Yes";

                if (vs.StartsWith("DS", StringComparison.OrdinalIgnoreCase) || string.Equals(st, "Pending", StringComparison.OrdinalIgnoreCase))
                    return "No";

                return "N/A";
            }

            var mappedList = allRequests
                .Select(doc =>
                {
                    string dept = ExtractDept(doc);
                    string rL1 = "-", rL2 = "-", rL3 = "-", rL4 = "-";

                    if (!string.IsNullOrEmpty(dept) && deptMap.TryGetValue(dept, out var h))
                    {
                        rL1 = !string.IsNullOrWhiteSpace(h.L1) ? h.L1 : "-";
                        rL2 = !string.IsNullOrWhiteSpace(h.L2) ? h.L2 : "-";
                        rL3 = !string.IsNullOrWhiteSpace(h.L3) ? h.L3 : "-";
                        rL4 = !string.IsNullOrWhiteSpace(h.L4) ? h.L4 : "-";
                    }
                    else if (!string.IsNullOrEmpty(dept))
                    {
                        rL1 = dept;
                    }

                    return new
                    {
                        Doc = doc,
                        L1 = rL1,
                        L2 = rL2,
                        L3 = rL3,
                        L4 = rL4,
                        Executed = ExtractExecuted(doc)
                    };
                })
                .ToList();

            if (!string.IsNullOrWhiteSpace(l1))
            {
                mappedList = mappedList.Where(r => r.L1.Contains(l1, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            var hierarchyGroups = mappedList
                .GroupBy(x => new { x.L1, x.L2, x.L3, x.L4 })
                .ToList();

            var now = DateTime.UtcNow;
            int thYear = now.Year < 2500 ? now.Year + 543 : now.Year;
            string reportDate = $"{now:dd/MM}/{thYear}";

            foreach (var group in hierarchyGroups)
            {
                int total = group.Count();
                int yesCount = group.Count(x => x.Executed == "Yes");
                int noCount = group.Count(x => x.Executed == "No");
                int naCount = group.Count(x => x.Executed == "N/A");

                double pct = total > 0 ? Math.Round((double)yesCount / total * 100, 2) : 0;

                resultDto.TableRows.Add(new DataDestructionProgressRowDto
                {
                    Date = reportDate,
                    L1 = group.Key.L1,
                    L2 = group.Key.L2,
                    L3 = group.Key.L3,
                    L4 = group.Key.L4,
                    PercentComplete = pct,
                    YesCount = yesCount,
                    NoCount = noCount,
                    NaCount = naCount,
                    Remark = $"ทำลายแล้ว {yesCount} จากทั้งหมด {total} รายการ"
                });
            }

            resultDto.TableRows = resultDto.TableRows
                .OrderBy(r => r.L1)
                .ThenBy(r => r.L2)
                .ThenBy(r => r.L3)
                .ThenBy(r => r.L4)
                .ToList();

            // Graph : % Complete per L
            resultDto.Graph1Data = resultDto.TableRows
                .GroupBy(r => r.L1)
                .Select(g => new ProgressGraphPointDto
                {
                    Department = g.Key,
                    PercentComplete = g.Sum(r => r.YesCount + r.NoCount + r.NaCount) > 0
                        ? Math.Round((double)g.Sum(r => r.YesCount) / g.Sum(r => r.YesCount + r.NoCount + r.NaCount) * 100, 2)
                        : 0
                }).ToList();

            // Graph : Yes / No / NA ratio per L (BRD Graph / )
            resultDto.Graph2Data = resultDto.TableRows
                .GroupBy(r => r.L1)
                .Select(g => new RatioGraphPointDto
                {
                    Department = g.Key,
                    SumOfYes = g.Sum(r => r.YesCount),
                    SumOfNo = g.Sum(r => r.NoCount),
                    SumOfNa = g.Sum(r => r.NaCount)
                }).ToList();

            return resultDto;
        }

        // Overdue Destruction Report
        public async Task<List<OverdueDestructionReportDto>> GetOverdueDestructionReportAsync(string? bu, int? year = null, int? month = null, string? status = null)
        {
            var today = DateTime.UtcNow.Date;
            var deptMap = await BuildDepartmentHierarchyMapAsync();

            var filterBuilder = Builders<BsonDocument>.Filter;
            var filter = filterBuilder.Lt("expireDate", today)
                       & filterBuilder.Ne("status", "Destroyed");

            if (!string.IsNullOrWhiteSpace(bu))
                filter &= filterBuilder.Regex("department", new BsonRegularExpression(bu.Trim(), "i"));

            if (year.HasValue && year.Value > 0)
            {
                int ceYear = year.Value > 2500 ? year.Value - 543 : year.Value;
                int beYear = ceYear + 543;
                filter &= filterBuilder.Or(
                    filterBuilder.Eq("year", ceYear),
                    filterBuilder.Eq("year", beYear),
                    filterBuilder.Eq("Year", ceYear),
                    filterBuilder.Eq("Year", beYear)
                );
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                filter &= filterBuilder.Or(
                    filterBuilder.Regex("status", new BsonRegularExpression(status.Trim(), "i")),
                    filterBuilder.Regex("validateStatus", new BsonRegularExpression(status.Trim(), "i"))
                );
            }

            var overdueDocs = await _destructionScheduleCollection.Find(filter)
                .Sort(Builders<BsonDocument>.Sort.Ascending("expireDate"))
                .Limit(10000)
                .ToListAsync();

            var overdueList = new List<OverdueDestructionReportDto>();

            foreach (var doc in overdueDocs)
            {
                DateTime expireDate = doc.Contains("expireDate") ? doc["expireDate"].ToUniversalTime() : DateTime.UtcNow;
                int daysOverdue = (today - expireDate.Date).Days;
                if (daysOverdue <= 0) continue;

                if (month.HasValue && month.Value >= 1 && month.Value <= 12)
                {
                    if (expireDate.Month != month.Value) continue;
                }

                string dept = doc.Contains("department") && !doc["department"].IsBsonNull ? doc["department"].AsString : "-";

                // Resolve L for BU column
                string buName = dept;
                if (deptMap.TryGetValue(dept, out var h) && h.L1 != "-")
                    buName = h.L1;

                overdueList.Add(new OverdueDestructionReportDto
                {
                    BU = buName,
                    AssetId = doc.Contains("makerCode") && !doc["makerCode"].IsBsonNull ? doc["makerCode"].AsString : (doc.Contains("_id") ? doc["_id"].ToString()! : "-"),
                    DocumentName = doc.Contains("documentName") && !doc["documentName"].IsBsonNull ? doc["documentName"].AsString : "-",
                    DueMonth = expireDate.ToString("MM"),
                    DueDate = expireDate,
                    Status = doc.Contains("status") && !doc["status"].IsBsonNull ? doc["status"].AsString : "Pending",
                    DaysOverdue = daysOverdue,
                    Maker = doc.Contains("makerName") && !doc["makerName"].IsBsonNull ? doc["makerName"].AsString : "-",
                    Remark = $"เกินกำหนดทำลาย {daysOverdue} วัน"
                });
            }

            return overdueList.OrderByDescending(x => x.DaysOverdue).ToList();
        }

        // Missing Evidence Report
        public async Task<List<MissingEvidenceReportDto>> GetMissingEvidenceReportAsync(string? bu, int? year = null, int? month = null, string? status = null)
        {
            var deptMap = await BuildDepartmentHierarchyMapAsync();

            var filterBuilder = Builders<BsonDocument>.Filter;
            var filter = filterBuilder.Regex("validateStatus", new BsonRegularExpression("^DS", "i"));

            if (!string.IsNullOrWhiteSpace(bu))
                filter &= filterBuilder.Regex("department", new BsonRegularExpression(bu.Trim(), "i"));

            if (year.HasValue && year.Value > 0)
            {
                int ceYear = year.Value > 2500 ? year.Value - 543 : year.Value;
                int beYear = ceYear + 543;
                filter &= filterBuilder.Or(
                    filterBuilder.Eq("year", ceYear),
                    filterBuilder.Eq("year", beYear),
                    filterBuilder.Eq("Year", ceYear),
                    filterBuilder.Eq("Year", beYear)
                );
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                filter &= filterBuilder.Or(
                    filterBuilder.Regex("status", new BsonRegularExpression(status.Trim(), "i")),
                    filterBuilder.Regex("validateStatus", new BsonRegularExpression(status.Trim(), "i"))
                );
            }

            var destroyedRequests = await _destructionScheduleCollection.Find(filter).Limit(10000).ToListAsync();
            var missingList = new List<MissingEvidenceReportDto>();

            foreach (var doc in destroyedRequests)
            {
                string destructionId = doc.Contains("_id") ? doc["_id"].ToString()! : "";
                if (string.IsNullOrEmpty(destructionId)) continue;

                var evFilter = Builders<BsonDocument>.Filter.Eq("destructionId", destructionId);
                long evCount = await _evidenceCollection.CountDocumentsAsync(evFilter);

                if (evCount == 0)
                {
                    DateTime? actualDate = null;
                    if (doc.Contains("destructionDate") && !doc["destructionDate"].IsBsonNull)
                        actualDate = doc["destructionDate"].ToUniversalTime();
                    else if (doc.Contains("updatedAt") && !doc["updatedAt"].IsBsonNull)
                        actualDate = doc["updatedAt"].ToUniversalTime();

                    if (month.HasValue && month.Value >= 1 && month.Value <= 12)
                    {
                        if (actualDate.HasValue && actualDate.Value.Month != month.Value) continue;
                    }

                    string dept = doc.Contains("department") && !doc["department"].IsBsonNull ? doc["department"].AsString : "-";
                    string buName = dept;
                    if (deptMap.TryGetValue(dept, out var h) && h.L1 != "-")
                        buName = h.L1;

                    missingList.Add(new MissingEvidenceReportDto
                    {
                        BU = buName,
                        AssetId = doc.Contains("makerCode") && !doc["makerCode"].IsBsonNull ? doc["makerCode"].AsString : destructionId,
                        DocumentName = doc.Contains("documentName") && !doc["documentName"].IsBsonNull ? doc["documentName"].AsString : "-",
                        ActualDestructionDate = actualDate,
                        Status = doc.Contains("validateStatus") && !doc["validateStatus"].IsBsonNull ? doc["validateStatus"].AsString : "DS",
                        EvidenceUploaded = "Waiting for upload",
                        Maker = doc.Contains("makerName") && !doc["makerName"].IsBsonNull ? doc["makerName"].AsString : "-",
                        Remark = "ทำลายข้อมูลเรียบร้อยแล้ว แต่ยังไม่ได้อัปโหลดหลักฐาน"
                    });
                }
            }

            return missingList;
        }

        // Audit Log Report
        public async Task<List<SecurityAuditLogReportDto>> GetAuditLogReportAsync(DateTime? startDate, DateTime? endDate, string? user, string? severity, string? action = null, int? pageNumber = null, int? pageSize = null)
        {
            var filterBuilder = Builders<AuditLog>.Filter;
            var filter = filterBuilder.Empty;

            if (startDate.HasValue)
                filter &= filterBuilder.Gte(x => x.timestamp, startDate.Value.Date);
            if (endDate.HasValue)
                filter &= filterBuilder.Lte(x => x.timestamp, endDate.Value.Date.AddDays(1).AddTicks(-1));
            if (!string.IsNullOrWhiteSpace(user))
                filter &= filterBuilder.Regex(x => x.userSystem, new BsonRegularExpression(user.Trim(), "i"));
            if (!string.IsNullOrWhiteSpace(severity))
                filter &= filterBuilder.Regex(x => x.severity, new BsonRegularExpression(severity.Trim(), "i"));
            if (!string.IsNullOrWhiteSpace(action))
                filter &= filterBuilder.Regex(x => x.actionPerformed, new BsonRegularExpression(action.Trim(), "i"));

            int limit = pageSize.HasValue && pageSize.Value > 0 ? pageSize.Value : 500;
            int skip = pageNumber.HasValue && pageNumber.Value > 1 ? (pageNumber.Value - 1) * limit : 0;

            var logs = await _auditLogCollection.Find(filter)
                .SortByDescending(x => x.timestamp)
                .Skip(skip)
                .Limit(limit)
                .ToListAsync();

            return logs.Select(x => new SecurityAuditLogReportDto
            {
                Timestamp = x.timestamp,
                UserSystem = x.userSystem ?? "-",
                ActionPerformed = x.actionPerformed ?? "-",
                ResourceAsset = x.resourceAsset ?? "-",
                Result = x.result ?? "-",
                Severity = x.severity ?? "Low",
                IpLocation = !string.IsNullOrWhiteSpace(x.ipLocation) ? x.ipLocation : "Internal",
                Notes = x.notes ?? "-"
            }).ToList();
        }
    }
}
