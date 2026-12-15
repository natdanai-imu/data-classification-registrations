using System;
using System.Threading.Tasks;
using MongoDB.Bson;
using MongoDB.Driver;
using api.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace api.Services
{
    public class ActivityLogService : IActivityLogService
    {
        private readonly IMongoCollection<BsonDocument> _activityLogCollection;
        private readonly IMongoCollection<BsonDocument>? _sequenceCollection;
        private readonly IMongoCollection<BsonDocument>? _registrationCollection;
        private readonly IHttpContextAccessor? _httpContextAccessor;
        private readonly ILogger<ActivityLogService>? _logger;

        public ActivityLogService(IMongoDatabase database, IHttpContextAccessor? httpContextAccessor = null, ILogger<ActivityLogService>? logger = null)
        {
            _activityLogCollection = database.GetCollection<BsonDocument>("activityLogs");
            _sequenceCollection = database.GetCollection<BsonDocument>("department_sequences");
            _registrationCollection = database.GetCollection<BsonDocument>("registrations");
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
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

        public async Task LogActivityAsync(string dataId, string actionBy, string actionName, string moduleName, string status, string description, string remark = "-", string? targetDepartment = null)
        {
            try
            {
                string finalUser = actionBy;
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

                // . Resolve Department
                string resolvedDept = targetDepartment?.Trim() ?? "";
                string resolvedMakerCode = "";

                if (string.IsNullOrEmpty(resolvedDept) && !string.IsNullOrWhiteSpace(dataId) && dataId != "-")
                {
                    try
                    {
                        if (_registrationCollection != null)
                        {
                            var regFilter = Builders<BsonDocument>.Filter.Or(
                                Builders<BsonDocument>.Filter.Eq("_id", ObjectId.TryParse(dataId, out var oId) ? (BsonValue)oId : BsonNull.Value),
                                Builders<BsonDocument>.Filter.Eq("ropaId", dataId),
                                Builders<BsonDocument>.Filter.Eq("makerCode", dataId)
                            );
                            var regDoc = await _registrationCollection.Find(regFilter).FirstOrDefaultAsync();
                            if (regDoc != null)
                            {
                                if (regDoc.Contains("department") && !regDoc["department"].IsBsonNull)
                                    resolvedDept = regDoc["department"].AsString;
                                if (regDoc.Contains("makerCode") && !regDoc["makerCode"].IsBsonNull)
                                    resolvedMakerCode = regDoc["makerCode"].AsString;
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

                // . Resolve AssetId strictly into {department}-{running:D} ( digits, NO year)
                string inputAssetId = dataId?.Trim() ?? "";
                string finalAssetId = "";

                var standardAssetMatch = System.Text.RegularExpressions.Regex.Match(inputAssetId, @"^[A-Za-z0-9]+-\d{4}$");
                if (standardAssetMatch.Success && inputAssetId.StartsWith(deptPrefix + "-", StringComparison.OrdinalIgnoreCase))
                {
                    finalAssetId = inputAssetId.ToUpperInvariant();
                }
                else
                {
                    int runningSeq = await GetNextAssetSequence(deptPrefix);
                    finalAssetId = $"{deptPrefix}-{runningSeq:D4}";
                }

                var now = DateTime.UtcNow;
                string fullRemark = !string.IsNullOrEmpty(description) ? description : remark;
                if (!string.IsNullOrEmpty(description) && !string.IsNullOrEmpty(remark) && remark != "-")
                {
                    fullRemark = $"{description} ({remark})";
                }
                if (!string.IsNullOrEmpty(inputAssetId) && inputAssetId.Contains("-20") && !fullRemark.Contains(inputAssetId))
                {
                    fullRemark = string.IsNullOrEmpty(fullRemark) ? $"รหัสเอกสาร: {inputAssetId}" : $"{fullRemark} (รหัสเอกสาร: {inputAssetId})";
                }

                var logEntity = new BsonDocument
                {
                    // Standard camelCase fields (read by Activity Log Report & UI)
                    { "assetId", finalAssetId },
                    { "oldValue", "" },
                    { "newValue", "" },
                    { "user", finalUser },
                    { "activity", actionName ?? "" },
                    { "pageFunction", moduleName ?? "" },
                    { "result", status ?? "Success" },
                    { "remark", fullRemark },
                    { "timestamp", now },
                    { "department", resolvedDept },

                    // Legacy PascalCase fields for backward compatibility
                    { "DataId", finalAssetId },
                    { "ActionBy", finalUser },
                    { "ActionName", actionName ?? "" },
                    { "ModuleName", moduleName ?? "" },
                    { "Status", status ?? "Success" },
                    { "Description", description ?? "" },
                    { "Remark", remark ?? "-" },
                    { "Timestamp", now }
                };

                await _activityLogCollection.InsertOneAsync(logEntity);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "[ActivityLogService Error]");
            }
        }
    }
}