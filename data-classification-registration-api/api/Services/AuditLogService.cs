using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Interfaces;
using api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

namespace api.Services
{
    public class AuditLogService : IAuditLogService
    {
        private readonly IMongoCollection<ActivityLog>? _activityLogCollection;
        private readonly IMongoCollection<AuditLog> _auditLogCollection = null!;

        private readonly IMongoCollection<AuditLog>? _securityAuditLogCollection;

        private readonly IMongoCollection<BsonDocument>? _sequenceCollection;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<AuditLogService> _logger;

        private readonly IMongoCollection<DataRegistration>? _registrationCollection;
        private readonly IMongoCollection<BsonDocument>? _destructionCollection;

        public AuditLogService(IMongoDatabase database, IHttpContextAccessor httpContextAccessor, ILogger<AuditLogService> logger)
        {
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;

            try
            {
                _activityLogCollection = database.GetCollection<ActivityLog>("activityLogs")!;
                _securityAuditLogCollection = database.GetCollection<AuditLog>("audit_logs")!;
                _auditLogCollection = database.GetCollection<AuditLog>("audit_logs");
                _sequenceCollection = database.GetCollection<BsonDocument>("department_sequences")!;
                _registrationCollection = database.GetCollection<DataRegistration>("registrations");
                _destructionCollection = database.GetCollection<BsonDocument>("destructions");
            }
            catch (Exception ex)
            {
                _logger.LogError($"[AuditLog Init Error]: เชื่อมต่อดีบีล้มเหลว: {ex.Message}");
            }
        }

        private async Task<int> GetNextAssetSequence(string deptPrefix)
        {
            if (_sequenceCollection == null) return 1;

            var sequenceId = $"ASSET_{deptPrefix.ToUpper()}";

            var filter = Builders<BsonDocument>.Filter.Eq("_id", sequenceId);
            var update = Builders<BsonDocument>.Update
                .Inc("lastSequence", 1)
                .SetOnInsert("deptPrefix", deptPrefix.ToUpper());

            var options = new FindOneAndUpdateOptions<BsonDocument>
            {
                IsUpsert = true,
                ReturnDocument = ReturnDocument.After
            };

            var result = await _sequenceCollection.FindOneAndUpdateAsync(filter, update, options);
            return result["lastSequence"].AsInt32;
        }

        public async Task LogActivityAsync(string assetId, string oldValue, string newValue, string user, string activity, string pageFunction, string resultStatus, string remark, string? department = "", MongoDB.Bson.BsonDocument? snapshotData = null)
        {
            try
            {
                if (_activityLogCollection == null) return;

                // Extract user from HttpContext if not specified or default System
                string finalUser = user;
                if ((string.IsNullOrWhiteSpace(finalUser) || finalUser.Equals("System", StringComparison.OrdinalIgnoreCase)) && _httpContextAccessor?.HttpContext != null)
                {
                    var claimsUser = _httpContextAccessor.HttpContext.User;
                    if (claimsUser != null && claimsUser.Identity != null && claimsUser.Identity.IsAuthenticated)
                    {
                        var nameClaim = claimsUser.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
                            ?? claimsUser.FindFirst("name")?.Value
                            ?? claimsUser.FindFirst("displayName")?.Value
                            ?? claimsUser.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                            ?? claimsUser.FindFirst("sub")?.Value;
                        if (!string.IsNullOrEmpty(nameClaim))
                        {
                            finalUser = nameClaim;
                        }
                    }
                }
                if (string.IsNullOrWhiteSpace(finalUser)) finalUser = "System";

                // . Resolve Department from document if missing
                string resolvedDept = department?.Trim() ?? "";
                string resolvedMakerCode = "";

                if (string.IsNullOrEmpty(resolvedDept) && !string.IsNullOrWhiteSpace(assetId) && assetId != "-")
                {
                    try
                    {
                        if (_registrationCollection != null)
                        {
                            var regFilter = ObjectId.TryParse(assetId, out var regOid)
                                ? Builders<DataRegistration>.Filter.Or(
                                    Builders<DataRegistration>.Filter.Eq("_id", regOid),
                                    Builders<DataRegistration>.Filter.Eq("ropaId", assetId),
                                    Builders<DataRegistration>.Filter.Eq("makerCode", assetId))
                                : Builders<DataRegistration>.Filter.Or(
                                    Builders<DataRegistration>.Filter.Eq("ropaId", assetId),
                                    Builders<DataRegistration>.Filter.Eq("makerCode", assetId));
                            var regDoc = await _registrationCollection.Find(regFilter).FirstOrDefaultAsync();
                            if (regDoc != null)
                            {
                                resolvedDept = regDoc.departMent ?? "";
                                resolvedMakerCode = regDoc.makerCode ?? "";
                            }
                        }

                        if (string.IsNullOrEmpty(resolvedDept) && _destructionCollection != null)
                        {
                            var desFilter = Builders<BsonDocument>.Filter.Or(
                                Builders<BsonDocument>.Filter.Eq("_id", ObjectId.TryParse(assetId, out var oId) ? (BsonValue)oId : BsonNull.Value),
                                Builders<BsonDocument>.Filter.Eq("id", assetId),
                                Builders<BsonDocument>.Filter.Eq("ropaId", assetId),
                                Builders<BsonDocument>.Filter.Eq("registrationId", assetId)
                            );
                            var desDoc = await _destructionCollection.Find(desFilter).FirstOrDefaultAsync();
                            if (desDoc != null)
                            {
                                if (desDoc.Contains("department") && !desDoc["department"].IsBsonNull)
                                    resolvedDept = desDoc["department"].AsString;
                                else if (desDoc.Contains("makerCode") && !desDoc["makerCode"].IsBsonNull)
                                    resolvedMakerCode = desDoc["makerCode"].AsString;
                            }
                        }
                    }
                    catch { }
                }

                if (string.IsNullOrWhiteSpace(resolvedDept))
                {
                    resolvedDept = "GEN";
                }

                string deptPrefix = resolvedDept.Trim().ToUpperInvariant();

                // . Resolve AssetId: preserve the actual identifier passed in (makerCode, id, or sequence)
                string inputAssetId = assetId?.Trim() ?? "";
                string finalAssetId = "";

                if (!string.IsNullOrWhiteSpace(inputAssetId) && inputAssetId != "-")
                {
                    finalAssetId = inputAssetId;
                }
                else if (!string.IsNullOrWhiteSpace(resolvedMakerCode))
                {
                    finalAssetId = resolvedMakerCode;
                }
                else
                {
                    int runningSeq = await GetNextAssetSequence(deptPrefix);
                    finalAssetId = $"{deptPrefix}-{runningSeq:D4}";
                }

                // If input had a makerCode, preserve it in remark if not present
                string fullRemark = remark ?? "";
                if (!string.IsNullOrEmpty(inputAssetId) && inputAssetId.Contains("-20") && !fullRemark.Contains(inputAssetId))
                {
                    fullRemark = string.IsNullOrEmpty(fullRemark) ? $"รหัสเอกสาร: {inputAssetId}" : $"{fullRemark} (รหัสเอกสาร: {inputAssetId})";
                }

                var now = DateTime.UtcNow;
                var logEntity = new ActivityLog
                {
                    assetId = finalAssetId,
                    oldValue = oldValue ?? "",
                    newValue = newValue ?? "",
                    user = finalUser,
                    activity = activity ?? "",
                    pageFunction = string.IsNullOrWhiteSpace(pageFunction) ? "Registration" : pageFunction,
                    result = string.IsNullOrWhiteSpace(resultStatus) ? "Success" : resultStatus,
                    remark = fullRemark,
                    timestamp = now,
                    department = resolvedDept,
                    snapshotData = snapshotData
                };

                await _activityLogCollection.InsertOneAsync(logEntity);
            }
            catch (Exception ex)
            {
                _logger.LogError($"[AuditLog Error]: {ex.Message}");
            }
        }

        public object GetActivityLogReport(QueryParameters query)
        {
            try
            {
                if (_activityLogCollection == null) return new List<ActivityLog>();

                var builder = Builders<ActivityLog>.Filter;
                var filter = builder.Empty;

                if (query.dateFrom.HasValue)
                {
                    filter &= builder.Gte(x => x.timestamp, query.dateFrom.Value.Date);
                }
                if (query.dateTo.HasValue)
                {
                    filter &= builder.Lte(x => x.timestamp, query.dateTo.Value.Date.AddDays(1).AddTicks(-1));
                }

                if (!string.IsNullOrWhiteSpace(query.user))
                {
                    filter &= builder.Regex(x => x.user, new BsonRegularExpression(query.user.Trim(), "i"));
                }

                if (!string.IsNullOrWhiteSpace(query.activity))
                {
                    filter &= builder.Regex(x => x.activity, new BsonRegularExpression(query.activity.Trim(), "i"));
                }

                if (!string.IsNullOrWhiteSpace(query.departMent))
                {
                    filter &= builder.Regex(x => x.department, new BsonRegularExpression(query.departMent.Trim(), "i"));
                }

                if (!string.IsNullOrEmpty(query.keyword))
                {
                    string search = query.keyword.Trim();
                    var searchRegex = new BsonRegularExpression(search, "i");
                    filter &= builder.Or(
                        builder.Regex(x => x.user, searchRegex),
                        builder.Regex(x => x.activity, searchRegex),
                        builder.Regex(x => x.assetId, searchRegex),
                        builder.Regex(x => x.remark, searchRegex),
                        builder.Regex(x => x.department, searchRegex)
                    );
                }

                var queryFind = _activityLogCollection.Find(filter).SortByDescending(x => x.timestamp);
                List<ActivityLog> logs;

                if (query.pageSize.HasValue && query.pageSize.Value > 0)
                {
                    int limit = query.pageSize.Value;
                    int pageNumber = query.pageNumber.HasValue && query.pageNumber.Value > 0 ? query.pageNumber.Value : 1;
                    int skip = (pageNumber - 1) * limit;
                    logs = queryFind.Skip(skip).Limit(limit).ToList();
                }
                else
                {
                    logs = queryFind.ToList();
                }

                return logs;
            }
            catch (Exception ex)
            {
                _logger.LogError($"[ActivityLog Read Error]: {ex.ToString()}");
                return new List<ActivityLog>();
            }
        }

        private string GetClientIpAddress()
        {
            var context = _httpContextAccessor.HttpContext;
            if (context == null) return "Unknown";

            var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                return forwardedFor.Split(',')[0].Trim();
            }

            return context.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        }

        public async Task LogSecurityAuditAsync(string user, string action, string resource, string result, string severity, string notes)
        {
            try
            {
                if (_securityAuditLogCollection == null) return;

                string ipAddress = GetClientIpAddress();

                var auditLog = new AuditLog
                {
                    timestamp = DateTime.UtcNow,
                    userSystem = string.IsNullOrWhiteSpace(user) ? "System" : user,
                    actionPerformed = action,
                    resourceAsset = resource,
                    result = result,
                    severity = severity,
                    ipLocation = ipAddress,
                    notes = notes
                };

                await _securityAuditLogCollection.InsertOneAsync(auditLog);
            }
            catch (Exception ex)
            {
                _logger.LogError($"[SecurityAuditLog Write Error]: {ex.Message}");
            }
        }

        public object GetAuditLogReport(QueryParameters query)
        {
            try
            {
                if (_securityAuditLogCollection == null) return new List<AuditLog>();

                var builder = Builders<AuditLog>.Filter;
                var filter = builder.Empty;

                if (query.dateFrom.HasValue)
                {
                    filter &= builder.Gte(x => x.timestamp, query.dateFrom.Value.Date);
                }
                if (query.dateTo.HasValue)
                {
                    filter &= builder.Lte(x => x.timestamp, query.dateTo.Value.Date.AddDays(1).AddTicks(-1));
                }

                if (!string.IsNullOrWhiteSpace(query.user))
                {
                    filter &= builder.Regex(x => x.userSystem, new BsonRegularExpression(query.user.Trim(), "i"));
                }

                if (!string.IsNullOrWhiteSpace(query.severity))
                {
                    filter &= builder.Regex(x => x.severity, new BsonRegularExpression(query.severity.Trim(), "i"));
                }

                if (!string.IsNullOrWhiteSpace(query.action))
                {
                    filter &= builder.Regex(x => x.actionPerformed, new BsonRegularExpression(query.action.Trim(), "i"));
                }

                if (!string.IsNullOrEmpty(query.keyword))
                {
                    string search = query.keyword.Trim();
                    var searchRegex = new BsonRegularExpression(search, "i");
                    filter &= builder.Or(
                        builder.Regex(x => x.userSystem, searchRegex),
                        builder.Regex(x => x.actionPerformed, searchRegex),
                        builder.Regex(x => x.resourceAsset, searchRegex),
                        builder.Regex(x => x.notes, searchRegex)
                    );
                }

                var queryFind = _securityAuditLogCollection.Find(filter).SortByDescending(x => x.timestamp);
                List<AuditLog> logs;

                if (query.pageSize.HasValue && query.pageSize.Value > 0)
                {
                    int limit = query.pageSize.Value;
                    int pageNumber = query.pageNumber.HasValue && query.pageNumber.Value > 0 ? query.pageNumber.Value : 1;
                    int skip = (pageNumber - 1) * limit;
                    logs = queryFind.Skip(skip).Limit(limit).ToList();
                }
                else
                {
                    logs = queryFind.ToList();
                }

                return logs;
            }
            catch (Exception ex)
            {
                _logger.LogError($"[SecurityAuditLog Read Error]: {ex.Message}");
                return new List<AuditLog>();
            }
        }

        public bool PurgeExpiredLogs()
        {
            return true;
        }

        public async Task<List<ActivityLogReportDto>> GetActivityLogReportAsync(DateTime? startDate, DateTime? endDate)
        {
            var builder = Builders<AuditLog>.Filter;
            var filter = builder.Empty;

            // ใช้ timestamp ตาม Model จริง
            if (startDate.HasValue)
            {
                filter &= builder.Gte(x => x.timestamp, startDate.Value.Date);
            }
            if (endDate.HasValue)
            {
                filter &= builder.Lte(x => x.timestamp, endDate.Value.Date.AddDays(1).AddTicks(-1));
            }

            var logs = await _auditLogCollection.Find(filter)
                .SortByDescending(x => x.timestamp)
                .ToListAsync();

            var reportData = logs.Select(x => new ActivityLogReportDto
            {
                AssetId = x.resourceAsset ?? "-",       
                OldValue = "-",                         
                NewValue = "-",                         
                Date = x.timestamp,                     
                User = x.userSystem ?? "-",             
                Activity = x.actionPerformed ?? "-",    
                PageFunction = "-",                     
                Result = x.result ?? "-",               
                Remark = x.notes ?? "-"                 
            }).ToList();

            return reportData;
        }
    }
}