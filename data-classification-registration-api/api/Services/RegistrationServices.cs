using System;
using System.Collections.Generic;
using System.Linq;
using api.Models.Entities;
using api.Models;
using api.Interfaces;
using api.Repositories;
using System.IO;
using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using MongoDB.Driver;
using MongoDB.Bson;
using System.Threading.Tasks;
using System.Reflection;
using Microsoft.Extensions.Logging;

namespace api.Services
{
    public class RegistrationService : IRegistrationService
    {
        private readonly IRegistrationRepository _repository;
        private readonly IMongoCollection<DataRegistration> _registrationCollection;
        private readonly IMongoCollection<BsonDocument> _activityLogCollection;
        private readonly IMongoCollection<BsonDocument> _deletedCollection;
        private readonly IMongoCollection<BsonDocument> _constantCollection;
        private readonly IMongoCollection<BsonDocument> _statusCollection;
        private readonly IMongoCollection<BsonDocument> _excelMappingCollection;
        private readonly IAuditLogService _auditLogService;
        private readonly IActivityLogService _activityLogService;
        private readonly IMongoCollection<MongoDB.Bson.BsonDocument>? _docTypeCollection;
        private readonly IMongoCollection<User> _usersCollection;
        private readonly Dictionary<string, List<string>> _workflowTransitions;
        private readonly ILogger<RegistrationService> _logger;

        public RegistrationService(IRegistrationRepository repository, IAuditLogService auditLogService, IActivityLogService activityLogService, IMongoDatabase database, ILogger<RegistrationService> logger)
        {
            _repository = repository;
            _auditLogService = auditLogService;
            _activityLogService = activityLogService;
            _logger = logger;
            _constantCollection = database.GetCollection<BsonDocument>("system_constant_settings");
            _statusCollection = database.GetCollection<BsonDocument>("workflow_status_configs");
            _excelMappingCollection = database.GetCollection<BsonDocument>("excel_template_mappings");
            _docTypeCollection = database.GetCollection<BsonDocument>("documenttypes");
            _activityLogCollection = database.GetCollection<BsonDocument>("activityLogs");
            _deletedCollection = database.GetCollection<BsonDocument>("deleted_registrations");
            _registrationCollection = database.GetCollection<DataRegistration>("registrations");
            _usersCollection = database.GetCollection<User>("users");

            // โหลด Workflow Transitions จาก workflow_status_configs ใน MongoDB
            _workflowTransitions = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var statusDocs = _statusCollection.Find(Builders<BsonDocument>.Filter.Empty).ToList();
                foreach (var doc in statusDocs)
                {
                    string rawKey = doc.GetValue("key", "").ToString()!;
                    string statusCode = rawKey.StartsWith("Status_", StringComparison.OrdinalIgnoreCase)
                        ? rawKey.Substring(7)
                        : rawKey;

                    if (doc.Contains("allowedNextStatuses") && doc["allowedNextStatuses"].IsBsonArray)
                    {
                        var allowed = doc["allowedNextStatuses"].AsBsonArray
                            .Select(v => v.ToString()!)
                            .ToList();
                        _workflowTransitions[statusCode] = allowed;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[RegistrationService] ไม่สามารถโหลด Workflow Transitions จาก MongoDB");
            }
        }

        private string GetAssetIdForLog(DataRegistration entity)
        {
            if (entity == null) return string.Empty;

            string dept = !string.IsNullOrWhiteSpace(entity.departMent) ? entity.departMent.Trim().ToUpperInvariant() : "GEN";

            if (entity.sequenceNumber > 0)
            {
                return $"{dept}-{entity.sequenceNumber:D4}";
            }

            if (!string.IsNullOrEmpty(entity.makerCode))
            {
                var parts = entity.makerCode.Split('-');
                if (parts.Length == 3 && int.TryParse(parts[2], out int seq))
                {
                    return $"{parts[0].ToUpperInvariant()}-{seq:D4}";
                }
            }

            return entity.makerCode ?? entity.Id ?? "";
        }

        private bool IsValidTransition(string? oldStatus, string newStatus)
        {
            if (string.IsNullOrEmpty(oldStatus)) return false;
            if (_workflowTransitions.TryGetValue(oldStatus, out var allowed))
                return allowed.Contains(newStatus, StringComparer.OrdinalIgnoreCase);
            return false;
        }

        public async Task<DataRegistration?> SaveFormRegistration(DataRegistrationDtos input)
        {
            var docDate = input.DocumentDate ?? DateTime.UtcNow;
            int finalYear = docDate.Year;
            if (finalYear > 2400)
                finalYear -= 543;

            var department = input.DepartMent;

            string defaultOwnerRole = GetConfigValue("Role_DataOwner", "Data Owner");
            string defaultDocTypeElec = GetConfigValue("DocTypeElectronic", "Electronic");

            var dataRole = !string.IsNullOrEmpty(input.DataRole) ? input.DataRole.Trim() : defaultOwnerRole;
            var DocumentTypeInput = !string.IsNullOrWhiteSpace(input.DocumentType) ? input.DocumentType.Trim() : defaultDocTypeElec;

            var seq = _repository.GetNextSequence(department!, finalYear);
            if (seq <= 0) seq = 1;

            var generatedMakerCode = !string.IsNullOrWhiteSpace(input.MakerCode)
                ? input.MakerCode.Trim()
                : (!string.IsNullOrWhiteSpace(input.LoginName) ? input.LoginName.Trim() : "System");

            var finalMakerName = !string.IsNullOrWhiteSpace(input.LoginName)
                ? input.LoginName.Trim()
                : "System";

            var finalCheckerName = !string.IsNullOrWhiteSpace(input.CheckerName) && input.CheckerName != "-"
                ? input.CheckerName.Trim()
                : "-";

            var finalBuHeadName = !string.IsNullOrWhiteSpace(input.BuHeadName) && input.BuHeadName != "-"
                ? input.BuHeadName.Trim()
                : "-";

            if (!string.IsNullOrWhiteSpace(department) && _usersCollection != null)
            {
                if (finalCheckerName == "-")
                {
                    var checkerUser = _usersCollection.Find(u => 
                        (u.DepartmentCode == department || u.DepartmentCode == department.ToUpper()) && 
                        (u.PermissionId == "Checker" || u.PermissionId == "checker") && 
                        u.IsActive
                    ).FirstOrDefault();
                    if (checkerUser != null)
                    {
                        finalCheckerName = !string.IsNullOrWhiteSpace(checkerUser.FullName) ? checkerUser.FullName : checkerUser.Username;
                    }
                }

                if (finalBuHeadName == "-")
                {
                    var buHeadUser = _usersCollection.Find(u => 
                        (u.DepartmentCode == department || u.DepartmentCode == department.ToUpper()) && 
                        (u.PermissionId == "BUHead" || u.PermissionId == "buhead" || u.PermissionId == "BU Head") && 
                        u.IsActive
                    ).FirstOrDefault();
                    if (buHeadUser != null)
                    {
                        finalBuHeadName = !string.IsNullOrWhiteSpace(buHeadUser.FullName) ? buHeadUser.FullName : buHeadUser.Username;
                    }
                }
            }

            var finalRopaId = !string.IsNullOrEmpty(input.RopaId) ? input.RopaId : $"ROPA-{Guid.NewGuid().ToString().Substring(0, 5).ToUpper()}";

            int defaultRetention = int.Parse(GetConfigValue("Default_RetentionPeriodMonths", "12"));
            int calculatedRetentionHardCopy = defaultRetention;
            int calculatedRetentionElectronic = defaultRetention;

            string configRoleUser = GetConfigValue("Role_DataUser", "Data User");

            if (!string.Equals(dataRole, configRoleUser, StringComparison.OrdinalIgnoreCase))
            {
                calculatedRetentionHardCopy = input.RetentionPeriodHardCopy ?? defaultRetention;
                calculatedRetentionElectronic = input.RetentionPeriodElectronic ?? defaultRetention;
            }
            else
            {
                calculatedRetentionHardCopy = 0;
                calculatedRetentionElectronic = 0;
            }

            string emptyDash = GetConfigValue("Default_EmptyDash", "-");
            string finalOwnerDeptString = emptyDash;
            if (string.Equals(dataRole, configRoleUser, StringComparison.OrdinalIgnoreCase))
            {
                finalOwnerDeptString = (input.AssociatedOwnerDept != null && input.AssociatedOwnerDept.Any())
                    ? string.Join(", ", input.AssociatedOwnerDept)
                    : emptyDash;
            }

            var entity = new DataRegistration
            {
                createdAt = DateTime.UtcNow,
                updatedAt = DateTime.UtcNow,
                makerName = finalMakerName,
                departMent = department!,
                sequenceNumber = seq,
                ropaId = finalRopaId,
                makerCode = generatedMakerCode,
                checkerName = finalCheckerName,
                buHeadName = finalBuHeadName,
                documentName = input.DocumentName!,
                documentType = DocumentTypeInput,
                hasCopies = !string.IsNullOrWhiteSpace(input.HasCopies) ? MapToYesNoDash(input.HasCopies) : "No",
                dataDescription = input.DataDescription!,
                purPose = input.Purpose!,
                classificationLevel = string.IsNullOrWhiteSpace(input.ClassificationLevel) ? "ข้อมูลทั่วไป" : input.ClassificationLevel,
                classificationReason = input.ClassificationReason!,
                dataRole = dataRole,
                associatedOwnerDept = finalOwnerDeptString,
                acquisitionMethod = input.AcquisitionMethod!,
                sourceFrom = !string.IsNullOrEmpty(input.SourceFrom) ? input.SourceFrom : emptyDash,

                // Storage fields
                storageMethodHardCopy = input.StorageMethodHardCopy,
                storageMethodElectronic = input.StorageMethodElectronic,
                storageLocationHardCopy = input.StorageLocationHardCopy,
                storageLocationElectronic = input.StorageLocationElectronic,
                copyDetailHardCopy = input.CopyDetailHardCopy,
                copyDetailElectronic = input.CopyDetailElectronic,
                storageSystemsCmdb = input.StorageSystemsCmdb ?? new List<string>(),

                // Access fields
                accessMeasureHardCopy = input.AccessMeasureHardCopy,
                accessMeasureElectronic = input.AccessMeasureElectronic,
                accessLimitHardCopy = input.AccessLimitHardCopy,
                accessLimitElectronic = input.AccessLimitElectronic,

                internalForwardHardCopy = input.InternalForwardHardCopy,
                internalForwardElectronic = input.InternalForwardElectronic,

                destructionMethodHardCopy = input.DestructionMethodHardCopy,
                destructionMethodElectronic = input.DestructionMethodElectronic,

                destructionPeriodHardMonths = input.DestructionPeriodHardMonths,
                destructionPeriodElecMonths = input.DestructionPeriodElecMonths,
                destrucdateHard = CalculateDestructionDate(docDate, calculatedRetentionHardCopy, input.DestructionPeriodHardMonths),
                destrucdateElec = CalculateDestructionDate(docDate, calculatedRetentionElectronic, input.DestructionPeriodElecMonths),

                isDisclosedExternallyHardCopy = MapToYesNoDash(input.IsDisclosedExternallyHardCopy),
                isDisclosedExternallyElectronic = MapToYesNoDash(input.IsDisclosedExternallyElectronic),
                externalReceiverName = input.ExternalReceiverName,
                disclosurePurpose = input.DisclosurePurpose,
                disclosureChannel = input.DisclosureChannel,
                disclosureEmailSender = input.DisclosureEmailSender,

                documentDate = docDate,
                year = finalYear,
                validateStatus = "MA01",

                retentionPeriodHardCopy = calculatedRetentionHardCopy,
                retentionPeriodElectronic = calculatedRetentionElectronic
            };
            await _repository.InsertAsync(entity);

            try
            {
                string properAssetId = GetAssetIdForLog(entity);

                var logEntity = new BsonDocument
                {
                    { "assetId", properAssetId },
                    { "oldValue", "" },
                    { "newValue", "" },
                    { "user", !string.IsNullOrEmpty(entity.makerName) ? entity.makerName : "System" },
                    { "activity", "Create Registration" },
                    { "pageFunction", "Registration" },
                    { "result", "Success" },
                    { "remark", $"สร้างทะเบียนข้อมูล {entity.documentName} / {entity.makerCode}" },
                    { "timestamp", DateTime.UtcNow },
                    { "department", string.IsNullOrEmpty(entity.departMent) ? "GEN" : entity.departMent.Trim() },
                    { "snapshotData", entity.ToBsonDocument() }
                };

                await _activityLogCollection.InsertOneAsync(logEntity);

                _logger.LogInformation("[AuditLog Success]: บันทึกประวัติหน้าฟอร์มของ {MakerName} เรียบร้อยแล้ว", entity.makerName);
            }
            catch (Exception exLog)
            {
                _logger.LogError(exLog, "[AuditLog SaveForm Error]");
            }

            if (_docTypeCollection != null && !string.IsNullOrEmpty(entity.makerCode))
            {
                var filter = Builders<MongoDB.Bson.BsonDocument>.Filter.Eq("MakerCode", entity.makerCode);
                var existingDoc = _docTypeCollection.Find(filter).FirstOrDefault();

                if (existingDoc == null)
                {
                    var newDocType = new MongoDB.Bson.BsonDocument
                    {
                        { "MakerCode", entity.makerCode },
                        { "DocumentName", entity.documentName },
                        { "DocumentType", entity.documentType },
                        { "status", "Active" },
                        { "createdAt", DateTime.UtcNow },
                        { "updatedAt", DateTime.UtcNow }
                    };
                    _docTypeCollection.InsertOne(newDocType);
                }
            }

            return entity;
        }

        public async Task<bool> UpdateData(DataRegistrationUpdateDto input)
        {
            if (input == null || string.IsNullOrWhiteSpace(input.Id)) return false;

            var entity = _repository.GetById(input.Id);
            if (entity == null) return false;

            var oldData = $"DocumentName:{entity.documentName}, ValidateStatus:{entity.validateStatus}, DataRole:{entity.dataRole}, AssociatedOwnerDept:{entity.associatedOwnerDept}";

            string swaggerEmpty = GetConfigValue("SwaggerEmptyString", "");
            string swaggerDefault = GetConfigValue("SwaggerDefaultString", "string");

            (string? Value, bool Changed) ProcessStringField(string? inputVal, string? currentVal)
            {
                if (inputVal != null &&
                    inputVal != swaggerEmpty &&
                    inputVal != swaggerDefault &&
                    currentVal != inputVal)
                {
                    return (inputVal, true);
                }
                return (currentVal, false);
            }
            bool localChanged = false;
            void ApplyUpdate(string? inputVal, string? currentVal, Action<string> setter)
            {
                if (inputVal == null) return;
                var result = ProcessStringField(inputVal, currentVal);
                if (result.Changed && result.Value != null)
                {
                    setter(result.Value);
                    localChanged = true;
                }
            }

            if (input.DepartMent != null) ApplyUpdate(input.DepartMent, entity.departMent, v => entity.departMent = v);
            if (input.RopaId != null) ApplyUpdate(input.RopaId, entity.ropaId, v => entity.ropaId = v);
            if (input.MakerCode != null) ApplyUpdate(input.MakerCode, entity.makerCode, v => entity.makerCode = v);
            if (input.CheckerName != null) ApplyUpdate(input.CheckerName, entity.checkerName, v => entity.checkerName = v);
            if (input.BuHeadName != null) ApplyUpdate(input.BuHeadName, entity.buHeadName, v => entity.buHeadName = v);
            if (!string.IsNullOrWhiteSpace(input.LoginName) && input.LoginName != "Unknown" && input.LoginName != "System")
                ApplyUpdate(input.LoginName, entity.makerName, v => entity.makerName = v);
            if (input.DocumentName != null) ApplyUpdate(input.DocumentName, entity.documentName, v => entity.documentName = v);

            if (input.DocumentType != null) ApplyUpdate(input.DocumentType, entity.documentType, v => entity.documentType = v);
            if (input.DataDescription != null) ApplyUpdate(input.DataDescription, entity.dataDescription, v => entity.dataDescription = v);
            if (input.Purpose != null) ApplyUpdate(input.Purpose, entity.purPose, v => entity.purPose = v);
            if (input.ClassificationLevel != null) ApplyUpdate(input.ClassificationLevel, entity.classificationLevel, v => entity.classificationLevel = v);
            if (input.ClassificationReason != null) ApplyUpdate(input.ClassificationReason, entity.classificationReason, v => entity.classificationReason = v);
            if (input.AcquisitionMethod != null) ApplyUpdate(input.AcquisitionMethod, entity.acquisitionMethod, v => entity.acquisitionMethod = v);
            if (input.SourceFrom != null) ApplyUpdate(input.SourceFrom, entity.sourceFrom, v => entity.sourceFrom = v);
            if (input.HasCopies != null) ApplyUpdate(MapToYesNoDash(input.HasCopies), entity.hasCopies, v => entity.hasCopies = v);
            
            // Storage fields
            if (input.StorageMethodHardCopy != null) ApplyUpdate(input.StorageMethodHardCopy, entity.storageMethodHardCopy, v => entity.storageMethodHardCopy = v);
            if (input.StorageMethodElectronic != null) ApplyUpdate(input.StorageMethodElectronic, entity.storageMethodElectronic, v => entity.storageMethodElectronic = v);
            if (input.StorageLocationHardCopy != null) ApplyUpdate(input.StorageLocationHardCopy, entity.storageLocationHardCopy, v => entity.storageLocationHardCopy = v);
            if (input.StorageLocationElectronic != null) ApplyUpdate(input.StorageLocationElectronic, entity.storageLocationElectronic, v => entity.storageLocationElectronic = v);
            if (input.CopyDetailHardCopy != null) ApplyUpdate(input.CopyDetailHardCopy, entity.copyDetailHardCopy, v => entity.copyDetailHardCopy = v);
            if (input.CopyDetailElectronic != null) ApplyUpdate(input.CopyDetailElectronic, entity.copyDetailElectronic, v => entity.copyDetailElectronic = v);
            
            if (input.DestructionMethodHardCopy != null) ApplyUpdate(input.DestructionMethodHardCopy, entity.destructionMethodHardCopy, v => entity.destructionMethodHardCopy = v);
            if (input.DestructionMethodElectronic != null) ApplyUpdate(input.DestructionMethodElectronic, entity.destructionMethodElectronic, v => entity.destructionMethodElectronic = v);
            
            // Access fields
            if (input.AccessMeasureHardCopy != null) ApplyUpdate(input.AccessMeasureHardCopy, entity.accessMeasureHardCopy, v => entity.accessMeasureHardCopy = v);
            if (input.AccessMeasureElectronic != null) ApplyUpdate(input.AccessMeasureElectronic, entity.accessMeasureElectronic, v => entity.accessMeasureElectronic = v);
            if (input.AccessLimitHardCopy != null) ApplyUpdate(input.AccessLimitHardCopy, entity.accessLimitHardCopy, v => entity.accessLimitHardCopy = v);
            if (input.AccessLimitElectronic != null) ApplyUpdate(input.AccessLimitElectronic, entity.accessLimitElectronic, v => entity.accessLimitElectronic = v);
            
            if (input.InternalForwardHardCopy != null) ApplyUpdate(input.InternalForwardHardCopy, entity.internalForwardHardCopy, v => entity.internalForwardHardCopy = v);
            if (input.InternalForwardElectronic != null) ApplyUpdate(input.InternalForwardElectronic, entity.internalForwardElectronic, v => entity.internalForwardElectronic = v);
            if (input.IsDisclosedExternallyHardCopy != null) ApplyUpdate(MapToYesNoDash(input.IsDisclosedExternallyHardCopy), entity.isDisclosedExternallyHardCopy, v => entity.isDisclosedExternallyHardCopy = v);
            if (input.IsDisclosedExternallyElectronic != null) ApplyUpdate(MapToYesNoDash(input.IsDisclosedExternallyElectronic), entity.isDisclosedExternallyElectronic, v => entity.isDisclosedExternallyElectronic = v);
            if (input.ExternalReceiverName != null) ApplyUpdate(input.ExternalReceiverName, entity.externalReceiverName, v => entity.externalReceiverName = v);
            if (input.DisclosurePurpose != null) ApplyUpdate(input.DisclosurePurpose, entity.disclosurePurpose, v => entity.disclosurePurpose = v);
            if (input.DisclosureChannel != null) ApplyUpdate(input.DisclosureChannel, entity.disclosureChannel, v => entity.disclosureChannel = v);
            if (input.DisclosureEmailSender != null) ApplyUpdate(input.DisclosureEmailSender, entity.disclosureEmailSender, v => entity.disclosureEmailSender = v);
            if (input.DataRole != null) ApplyUpdate(input.DataRole, entity.dataRole, v => entity.dataRole = v);

            // Document Date & Year Update
            if (input.DocumentDate.HasValue && input.DocumentDate.Value.Date != entity.documentDate?.Date)
            {
                DateTime docDate = input.DocumentDate.Value;
                entity.documentDate = docDate.Date;
                entity.year = docDate.Year;
                localChanged = true;
            }

            // Associated Owner Dept for Data User
            string configRoleUser = GetConfigValue("Role_DataUser", "Data User");
            string emptyDash = GetConfigValue("Default_EmptyDash", "-");
            if (input.AssociatedOwnerDept != null && !input.AssociatedOwnerDept.Contains(swaggerDefault))
            {
                string finalOwnerDeptString = input.AssociatedOwnerDept.Any()
                    ? string.Join(", ", input.AssociatedOwnerDept)
                    : emptyDash;
                if (entity.associatedOwnerDept != finalOwnerDeptString)
                {
                    entity.associatedOwnerDept = finalOwnerDeptString;
                    localChanged = true;
                }
            }

            // Retention Periods
            if (input.RetentionPeriodHardCopy.HasValue && input.RetentionPeriodHardCopy.Value > 0 && input.RetentionPeriodHardCopy.Value != entity.retentionPeriodHardCopy)
            {
                entity.retentionPeriodHardCopy = input.RetentionPeriodHardCopy.Value;
                localChanged = true;
            }
            if (input.RetentionPeriodElectronic.HasValue && input.RetentionPeriodElectronic.Value > 0 && input.RetentionPeriodElectronic.Value != entity.retentionPeriodElectronic)
            {
                entity.retentionPeriodElectronic = input.RetentionPeriodElectronic.Value;
                localChanged = true;
            }

            // Destruction Cycles
            if (input.DestructionPeriodHardMonths.HasValue && input.DestructionPeriodHardMonths.Value > 0 && input.DestructionPeriodHardMonths.Value != entity.destructionPeriodHardMonths)
            {
                entity.destructionPeriodHardMonths = input.DestructionPeriodHardMonths.Value;
                localChanged = true;
            }
            if (input.DestructionPeriodElecMonths.HasValue && input.DestructionPeriodElecMonths.Value > 0 && input.DestructionPeriodElecMonths.Value != entity.destructionPeriodElecMonths)
            {
                entity.destructionPeriodElecMonths = input.DestructionPeriodElecMonths.Value;
                localChanged = true;
            }

            if (input.StorageSystemsCmdb != null && !input.StorageSystemsCmdb.Contains(swaggerDefault) && entity.storageSystemsCmdb != input.StorageSystemsCmdb)
            {
                entity.storageSystemsCmdb = input.StorageSystemsCmdb;
                localChanged = true;
            }

            // Recalculate destruction dates with fallback destruction cycles if missing
            int defaultCycle = 12;
            DateTime baseDocDate = entity.documentDate ?? DateTime.UtcNow;

            if (entity.retentionPeriodHardCopy.HasValue && entity.retentionPeriodHardCopy.Value > 0)
            {
                if (!entity.destructionPeriodHardMonths.HasValue || entity.destructionPeriodHardMonths.Value <= 0)
                {
                    entity.destructionPeriodHardMonths = defaultCycle;
                }
                entity.destrucdateHard = CalculateDestructionDate(baseDocDate, entity.retentionPeriodHardCopy, entity.destructionPeriodHardMonths);
            }
            else
            {
                entity.destrucdateHard = null;
            }

            if (entity.retentionPeriodElectronic.HasValue && entity.retentionPeriodElectronic.Value > 0)
            {
                if (!entity.destructionPeriodElecMonths.HasValue || entity.destructionPeriodElecMonths.Value <= 0)
                {
                    entity.destructionPeriodElecMonths = defaultCycle;
                }
                entity.destrucdateElec = CalculateDestructionDate(baseDocDate, entity.retentionPeriodElectronic, entity.destructionPeriodElecMonths);
            }
            else
            {
                entity.destrucdateElec = null;
            }

            entity.validateStatus = "MA01";
            entity.updatedAt = DateTime.UtcNow;
            _repository.Update(entity);

            if (!localChanged)
            {
                return true;
            }

            string defaultSystemUser = GetConfigValue("Default_SystemUser", "System");
            string auditUser = !string.IsNullOrWhiteSpace(input.LoginName) ? input.LoginName : defaultSystemUser;

            await _auditLogService.LogActivityAsync(
                GetAssetIdForLog(entity), oldData,
                $"DocumentName:{entity.documentName}, ValidateStatus:{entity.validateStatus}, DataRole:{entity.dataRole}, AssociatedOwnerDept:{entity.associatedOwnerDept}",
                auditUser, "Edit Registration",
                "Registration", "Success",
                $"แก้ไขข้อมูลเอกสาร: {entity.documentName}",
                department: entity.departMent,
                snapshotData: entity.ToBsonDocument()
            );

            return true;
        }

        public async Task<bool> DeleteData(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out _)) return false;
            var entity = _registrationCollection.Find(x => x.Id == id).FirstOrDefault();
            if (entity == null) return false;

            try
            {
                var backupDoc = new BsonDocument
                {
                    { "registrationId", entity.Id ?? id },
                    { "makerCode", entity.makerCode ?? "" },
                    { "dataName", entity.documentName ?? "" },
                    { "action", "Hard Delete & Archived" },
                    { "deletedBy", entity.makerName ?? "System" },
                    { "deletedAt", DateTime.UtcNow },
                    { "fullSnapshotData", entity.ToBsonDocument() }
                };

                await _deletedCollection.InsertOneAsync(backupDoc);

                var result = await _registrationCollection.DeleteOneAsync(x => x.Id == id);

                if (result.DeletedCount > 0)
                {
                    await _auditLogService.LogActivityAsync(
                        GetAssetIdForLog(entity), $"DocumentName:{entity.documentName}", "Status: Permanently Deleted",
                        entity.makerName ?? "System", "Hard Delete Registration",
                        "Registration", "Success",
                        $"ลบข้อมูลทะเบียนถาวรและย้ายไป Archive: {entity.documentName}",
                        department: entity.departMent,
                        snapshotData: entity.ToBsonDocument()
                    );
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[DeleteData Hard Delete & Backup Error]");
            }

            return false;
        }

        public async Task<string> ExecuteExcelImport(object file, string owner)
        {
            int successCount = 0;
            string targetDepartment = "";
            string licenseHolder = !string.IsNullOrWhiteSpace(owner) && owner.Trim().Length >= 3
                ? owner.Trim()
                : "User";

            var constants = _constantCollection.Find(Builders<BsonDocument>.Filter.Empty).ToList();
            var constantsCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var doc in constants)
            {
                if (doc.Contains("key") && doc.Contains("value"))
                    constantsCache[doc["key"].ToString()!] = doc["value"].ToString()!;
            }

            string GetConfigValueCached(string key, string defaultValue) =>
                constantsCache.TryGetValue(key, out var val) ? val : defaultValue;

            string emptyDash = GetConfigValueCached("Default_EmptyDash", "-");
            int systemRetentionMonths = int.Parse(GetConfigValueCached("Default_RetentionPeriodMonths", "12"));
            string globalRoleUser = GetConfigValueCached("Data_RoleDataUser", "Data User");
            string configRoleOwner = GetConfigValueCached("Data_RoleDataOwner", "Data Owner");
            string configDocTypeHard = GetConfigValueCached("DocTypeHardCopy", "Hard Copy");
            string configDocTypeElectronic = GetConfigValueCached("DocTypeElectronic", "Electronic");

            var formFile = file as IFormFile;
            if (formFile == null) throw new Exception("ข้อมูลไฟล์ที่ส่งเข้ามาไม่ถูกต้อง");

            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

            var allRows = new List<string[]>();
            int colCount = 0;

            using (var stream = formFile.OpenReadStream())
            using (var reader = ExcelDataReader.ExcelReaderFactory.CreateReader(stream))
            {
                while (reader.Read())
                {
                    int fieldCount = reader.FieldCount;
                    if (fieldCount > colCount) colCount = fieldCount;

                    var row = new string[fieldCount];
                    for (int c = 0; c < fieldCount; c++)
                    {
                        var cellValue = reader.GetValue(c);
                        if (cellValue is DateTime dt)
                        {
                            row[c] = dt.ToString("yyyy-MM-dd");
                        }
                        else
                        {
                            row[c] = cellValue?.ToString()?.Trim() ?? "";
                        }
                    }
                    allRows.Add(row);
                }
            }

            if (allRows.Count == 0) throw new Exception("ไม่พบข้อมูลในไฟล์ Excel");

            int startHeaderRow = -1;
            for (int r = 0; r < allRows.Count; r++)
            {
                foreach (var cell in allRows[r])
                {
                    if (cell.Contains("หน่วยงาน") || cell.Contains("ชื่อเอกสาร"))
                    {
                        startHeaderRow = r;
                        break;
                    }
                }
                if (startHeaderRow != -1) break;
            }
            if (startHeaderRow == -1) throw new Exception("ไม่พบหัวคอลัมน์ 'หน่วยงาน' หรือ 'ชื่อเอกสาร' ในไฟล์ Excel กรุณาตรวจสอบเทมเพลต");

            int dataStartRow = startHeaderRow + 4;

            var columnMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            string lastH1 = "", lastH2 = "", lastH3 = "", lastH4 = "";

            for (int col = 0; col < colCount; col++)
            {
                string h1 = startHeaderRow < allRows.Count && col < allRows[startHeaderRow].Length ? allRows[startHeaderRow][col] : "";
                string h2 = (startHeaderRow + 1) < allRows.Count && col < allRows[startHeaderRow + 1].Length ? allRows[startHeaderRow + 1][col] : "";
                string h3 = (startHeaderRow + 2) < allRows.Count && col < allRows[startHeaderRow + 2].Length ? allRows[startHeaderRow + 2][col] : "";
                string h4 = (startHeaderRow + 3) < allRows.Count && col < allRows[startHeaderRow + 3].Length ? allRows[startHeaderRow + 3][col] : "";

                if (!string.IsNullOrEmpty(h1)) lastH1 = h1; else h1 = lastH1;
                if (!string.IsNullOrEmpty(h2)) lastH2 = h2; else h2 = lastH2;
                if (!string.IsNullOrEmpty(h3)) lastH3 = h3; else h3 = lastH3;
                if (!string.IsNullOrEmpty(h4)) lastH4 = h4; else h4 = lastH4;

                string finalHeaderKey = System.Text.RegularExpressions.Regex.Replace($"{h1} {h2} {h3} {h4}", @"\s+", " ").Trim();

                if (!string.IsNullOrEmpty(finalHeaderKey))
                {
                    if (!columnMap.ContainsKey(finalHeaderKey))
                        columnMap[finalHeaderKey] = col;
                }
            }

            int colTopSecret = 6, colSecret = 7, colInternal = 8, colPublic = 9, colDocDate = 33;
            int colDestructMethodHard = -1, colDestructMethodElec = -1;
            int colDestructCycleHard = -1, colDestructCycleElec = -1;
            int colRetentionHard = -1, colRetentionElec = -1;

            foreach (var kvp in columnMap)
            {
                string cleanKey = System.Text.RegularExpressions.Regex.Replace(kvp.Key.ToUpperInvariant(), @"\s+", "");
                if (cleanKey.Contains("วันที่เอกสาร")) { colDocDate = kvp.Value; continue; }

                bool isHard = cleanKey.Contains("HARDCOPY") || cleanKey.Contains("กระดาษ") || cleanKey.Contains("ตู้") || cleanKey.Contains("แฟ้ม") || cleanKey.Contains("ต้นฉบับ");
                bool isElec = cleanKey.Contains("ELECTRONIC") || cleanKey.Contains("อิเล็กทรอนิกส์") || cleanKey.Contains("ไฟล์") || cleanKey.Contains("ระบบ") || cleanKey.Contains("SERVER") || cleanKey.Contains("CLOUD");

                if ((cleanKey.Contains("9.5.1") || cleanKey.Contains("วิธีการทำลาย")) && isHard) colDestructMethodHard = kvp.Value;
                else if ((cleanKey.Contains("9.5.1") || cleanKey.Contains("วิธีการทำลาย")) && isElec) colDestructMethodElec = kvp.Value;
                else if ((cleanKey.Contains("9.5.2") || cleanKey.Contains("รอบการทำลาย")) && isHard) colDestructCycleHard = kvp.Value;
                else if ((cleanKey.Contains("9.5.2") || cleanKey.Contains("รอบการทำลาย")) && isElec) colDestructCycleElec = kvp.Value;
                else if ((cleanKey.Contains("9.2.2") || cleanKey.Contains("ระยะเวลาจัดเก็บ")) && isHard) colRetentionHard = kvp.Value;
                else if ((cleanKey.Contains("9.2.2") || cleanKey.Contains("ระยะเวลาจัดเก็บ")) && isElec) colRetentionElec = kvp.Value;
            }

            string CleanHeaderString(string input)
            {
                if (string.IsNullOrEmpty(input)) return "";
                return System.Text.RegularExpressions.Regex.Replace(input, @"[\s\u200B-\u200D\uFEFF]+", "").ToUpperInvariant();
            }

            int FindColFallback(string[] mainKeywords, string[] typeKeywords = null!)
            {
                var match = columnMap.FirstOrDefault(k =>
                {
                    string upperKey = k.Key.ToUpperInvariant();
                    bool hasMain = mainKeywords.Any(kw => upperKey.Contains(kw.ToUpperInvariant()));
                    if (!hasMain) return false;

                    if (typeKeywords != null && typeKeywords.Length > 0)
                    {
                        bool hasType = typeKeywords.Any(kw => upperKey.Contains(kw.ToUpperInvariant()));
                        if (!hasType) return false;
                    }

                    return true;
                });
                return match.Key != null ? match.Value : -1;
            }

            var propertySetters = new List<(Action<DataRegistration, string> Setter, int ColIndex, string PropName)>();

            string[] kwHard = new[] { "HARD", "กระดาษ", "PHYSICAL", "ตู้", "แฟ้ม", "ห้อง", "ต้นฉบับ" };
            string[] kwElec = new[] { "ELEC", "อิเล็กทรอนิกส์", "ไฟล์", "ระบบ", "SERVER", "CLOUD", "DRIVE", "ฐานข้อมูล" };

            var dbRegistrationMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var mappings = _excelMappingCollection.Find(Builders<BsonDocument>.Filter.Empty).ToList();
            foreach (var doc in mappings)
            {
                string k = doc.GetValue("key").ToString()!;
                if (k.Equals("TargetSheetName", StringComparison.OrdinalIgnoreCase)) continue;
                dbRegistrationMap[k] = doc.GetValue("value").ToString()!;
            }
            if (dbRegistrationMap.ContainsKey("documentName")) dbRegistrationMap["documentName"] = "1. ชื่อเอกสาร/ ข้อมูล";
            if (dbRegistrationMap.ContainsKey("classificationReason")) dbRegistrationMap["classificationReason"] = "7.เหตุผลในการ กำหนดชั้นความลับ";
            if (dbRegistrationMap.ContainsKey("departMent")) dbRegistrationMap["departMent"] = "หน่วยงาน";

            foreach (var mapping in dbRegistrationMap)
            {
                string propName = mapping.Key;
                string thHeaderName = mapping.Value;

                if (propName.StartsWith("destruction", StringComparison.OrdinalIgnoreCase) ||
                    propName.StartsWith("retention", StringComparison.OrdinalIgnoreCase))
                    continue;

                var prop = typeof(DataRegistration).GetProperty(propName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (prop == null) continue;

                string cleanDbHeader = CleanHeaderString(thHeaderName);
                int colIndex = -1;

                if (propName.Equals("externalReceiverName", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.4.2", "ชื่อหน่วยงานภายนอก" });
                else if (propName.Equals("storageLocationHardCopy", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.2.1", "วิธีการจัดเก็บ", "สถานที่จัดเก็บ" }, kwHard);
                else if (propName.Equals("storageLocationElectronic", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.2.1", "วิธีการจัดเก็บ", "สถานที่จัดเก็บ" }, kwElec);
                else if (propName.Equals("accessMeasureHardCopy", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.3.1", "สิทธิ์", "มาตรการ", "เข้าถึง" }, kwHard);
                else if (propName.Equals("accessMeasureElectronic", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.3.1", "สิทธิ์", "มาตรการ", "เข้าถึง" }, kwElec);
                else if (propName.Equals("internalForwardHardCopy", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.3.2", "ส่งต่อ" }, kwHard);
                else if (propName.Equals("internalForwardElectronic", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.3.2", "ส่งต่อ" }, kwElec);
                else if (propName.Equals("isDisclosedExternallyHardCopy", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.4.1", "เปิดเผย", "ภายนอก" }, kwHard);
                else if (propName.Equals("isDisclosedExternallyElectronic", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.4.1", "เปิดเผย", "ภายนอก" }, kwElec);
                else if (propName.Equals("disclosurePurpose", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.4.3", "วัตถุประสงค์การเปิดเผย", "วัตถุประสงค์ในการเปิดเผย" });
                else if (propName.Equals("disclosureChannel", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.4.4", "ช่องทางการเปิดเผย", "ช่องทางใด" });
                else if (propName.Equals("disclosureEmailSender", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.4.5", "อีเมล", "E-mail" });
                else if (propName.Equals("sourceFrom", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.1.2", "แหล่งที่มา", "รับจาก" });
                else if (propName.Equals("acquisitionMethod", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "9.1.1", "วิธีการได้มา", "ช่องทาง" });
                else if (propName.Equals("classificationReason", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "7.", "ชั้นความลับ", "เหตุผล" });
                else if (propName.Equals("departMent", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "หน่วยงาน" });
                else if (propName.Equals("documentName", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "1.", "ชื่อเอกสาร" });
                else if (propName.Equals("dataRole", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "8.", "บทบาท", "ROLE" });
                else if (propName.Equals("documentType", StringComparison.OrdinalIgnoreCase)) colIndex = FindColFallback(new[] { "2.", "ประเภท", "รูปแบบ" });

                if (colIndex == -1)
                {
                    var matchedKvp = columnMap.FirstOrDefault(kvp => CleanHeaderString(kvp.Key) == cleanDbHeader);
                    if (matchedKvp.Key != null)
                    {
                        colIndex = matchedKvp.Value;
                    }
                    else
                    {
                        var fallbackMatch = columnMap.FirstOrDefault(kvp =>
                            CleanHeaderString(kvp.Key).Contains(cleanDbHeader) ||
                            cleanDbHeader.Contains(CleanHeaderString(kvp.Key)));

                        if (fallbackMatch.Key != null)
                        {
                            colIndex = fallbackMatch.Value;
                        }
                    }
                }

                if (colIndex < 0) continue;

                int capturedCol = colIndex;

                if (prop.PropertyType == typeof(string))
                {
                    string capturedPropName = propName;
                    var capturedProp = prop;
                    Action<DataRegistration, string> stringSetter = (entity, val) =>
                    {
                        if (capturedPropName.Equals("hasCopies", StringComparison.OrdinalIgnoreCase) ||
                            capturedPropName.Equals("isDisclosedExternallyHardCopy", StringComparison.OrdinalIgnoreCase) ||
                            capturedPropName.Equals("isDisclosedExternallyElectronic", StringComparison.OrdinalIgnoreCase))
                            capturedProp.SetValue(entity, MapToYesNoDash(val));
                        else
                            capturedProp.SetValue(entity, val);
                    };
                    propertySetters.Add((stringSetter, capturedCol, propName));
                }
                else if (prop.PropertyType == typeof(int) || prop.PropertyType == typeof(int?))
                {
                    bool isNullable = prop.PropertyType == typeof(int?);
                    var capturedProp = prop;
                    propertySetters.Add(((entity, val) =>
                    {
                        if (string.IsNullOrWhiteSpace(val) || val.Trim() == "-" || val.Contains("ไม่มี"))
                        { if (isNullable) capturedProp.SetValue(entity, null); else capturedProp.SetValue(entity, 0); }
                        else
                        {
                            var match = System.Text.RegularExpressions.Regex.Match(val, @"\d+");
                            if (match.Success) capturedProp.SetValue(entity, int.Parse(match.Value));
                            else { if (isNullable) capturedProp.SetValue(entity, null); else capturedProp.SetValue(entity, 0); }
                        }
                    }, capturedCol, propName));
                }
                else if (prop.PropertyType == typeof(List<string>))
                {
                    var capturedProp = prop;
                    propertySetters.Add(((entity, val) =>
                    {
                        if (!string.IsNullOrEmpty(val))
                            capturedProp.SetValue(entity, val.Split(',').Select(x => x.Trim()).ToList());
                    }, capturedCol, propName));
                }
            }

            var preparedItems = new ConcurrentBag<DataRegistration>();
            var deptStartSeqs = new ConcurrentDictionary<(string Dept, int Year), int>();
            var lockObj = new object();

            Parallel.For(dataStartRow, allRows.Count, rowIndex =>
            {
                try
                {
                    var rowData = allRows[rowIndex];

                    string GetCell(int colIdx) =>
                        colIdx >= 0 && colIdx < rowData.Length ? rowData[colIdx] : "";

                    bool hasAnyData = propertySetters.Any(s => !string.IsNullOrWhiteSpace(GetCell(s.ColIndex)));
                    if (!hasAnyData) return;

                    string generatedRopaId = $"ROPA-{Guid.NewGuid().ToString()[..5].ToUpper()}";
                    var entity = new DataRegistration
                    {
                        Id = ObjectId.GenerateNewId().ToString(),
                        createdAt = DateTime.UtcNow,
                        updatedAt = DateTime.UtcNow,
                        makerName = owner ?? "User",
                        makerCode = owner ?? "User",
                        checkerName = "-",
                        buHeadName = "-",
                        departMent = "",
                        ropaId = generatedRopaId,
                        hasCopies = "",
                        dataDescription = "",
                        purPose = "",
                        classificationLevel = "",
                        classificationReason = "",
                        dataRole = "",
                        associatedOwnerDept = emptyDash,
                        acquisitionMethod = "",
                        sourceFrom = emptyDash,
                        storageSystemsCmdb = new List<string>(),
                        validateStatus = "BU02"
                    };

                    foreach (var (setter, colIdx, _) in propertySetters)
                        setter(entity, GetCell(colIdx));

                    if (string.IsNullOrWhiteSpace(entity.acquisitionMethod))
                        entity.acquisitionMethod = "Excel Import";

                    entity.hasCopies = !string.IsNullOrWhiteSpace(entity.hasCopies) && entity.hasCopies != "-" ? MapToYesNoDash(entity.hasCopies) : "No";
                    entity.departMent = entity.departMent?.Trim() ?? "";

                    if (string.IsNullOrEmpty(targetDepartment) && !string.IsNullOrEmpty(entity.departMent))
                        lock (lockObj) { if (string.IsNullOrEmpty(targetDepartment)) targetDepartment = entity.departMent; }

                    string rawDateText = GetCell(colDocDate);
                    DateTime docDate = DateTime.Today;
                    if (!string.IsNullOrEmpty(rawDateText))
                    {
                        if (double.TryParse(rawDateText, out double oaDate))
                        { try { docDate = DateTime.FromOADate(oaDate); } catch { } }
                        else
                        {
                            string[] formats = { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "yyyy-MM-ddTHH:mm:ss.fffZ" };
                            if (!DateTime.TryParseExact(rawDateText, formats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out docDate))
                                DateTime.TryParse(rawDateText, out docDate);
                        }
                    }
                    entity.documentDate = docDate.Date;
                    entity.year = docDate.Year;

                    var cleanRole = entity.dataRole?.Trim() ?? "";
                    if (!string.IsNullOrEmpty(cleanRole))
                    {
                        if (cleanRole.Contains("User", StringComparison.OrdinalIgnoreCase) || cleanRole.Contains("ผู้ใช้") || cleanRole.Contains("ใช้งาน"))
                            entity.dataRole = globalRoleUser;
                        else if (cleanRole.Contains("Owner", StringComparison.OrdinalIgnoreCase) || cleanRole.Contains("ควบคุม") || cleanRole.Contains("เจ้าของ"))
                            entity.dataRole = configRoleOwner;
                    }

                    var cleanDocType = entity.documentType?.Trim() ?? "";
                    if (!string.IsNullOrEmpty(cleanDocType))
                    {
                        if (cleanDocType.Contains("Both", StringComparison.OrdinalIgnoreCase) || cleanDocType.Contains("ทั้งคู่") ||
                           (cleanDocType.Contains("กระดาษ") && (cleanDocType.Contains("ไฟล์") || cleanDocType.Contains("ระบบ"))))
                            entity.documentType = "Both";
                        else if (cleanDocType.Contains("Hard", StringComparison.OrdinalIgnoreCase) || cleanDocType.Contains("กระดาษ"))
                            entity.documentType = configDocTypeHard;
                        else if (cleanDocType.Contains("Electronic", StringComparison.OrdinalIgnoreCase) || cleanDocType.Contains("ไฟล์") || cleanDocType.Contains("ระบบ"))
                            entity.documentType = configDocTypeElectronic;
                    }
                    else entity.documentType = configDocTypeElectronic;

                    string topSecVal = GetCell(colTopSecret);
                    string secVal = GetCell(colSecret);
                    string intVal = GetCell(colInternal);
                    string pubVal = GetCell(colPublic);
                    entity.classificationLevel =
                        !string.IsNullOrWhiteSpace(topSecVal) ? "ข้อมูลลับมาก" :
                        !string.IsNullOrWhiteSpace(secVal) ? "ข้อมูลลับ" :
                        !string.IsNullOrWhiteSpace(intVal) ? "ข้อมูลที่ใช้ภายใน" : "ข้อมูลทั่วไป";

                    string safeDept = string.IsNullOrWhiteSpace(entity.departMent) ? "GEN" : entity.departMent.Trim();
                    var cacheKey = (safeDept, docDate.Year);
                    int currentSeq = deptStartSeqs.AddOrUpdate(cacheKey,
                        k => { int dbSeq = _repository.GetNextSequence(k.Dept, k.Year); return dbSeq <= 0 ? 1 : dbSeq; },
                        (k, oldSeq) => oldSeq + 1);
                    entity.sequenceNumber = currentSeq;

                    entity.makerCode = !string.IsNullOrEmpty(entity.makerCode) ? entity.makerCode : (!string.IsNullOrEmpty(entity.makerName) ? entity.makerName : (owner ?? "User"));
                    entity.checkerName = !string.IsNullOrEmpty(entity.checkerName) ? entity.checkerName : "-";
                    entity.buHeadName = !string.IsNullOrEmpty(entity.buHeadName) ? entity.buHeadName : "-";

                    if (string.Equals(entity.dataRole, globalRoleUser, StringComparison.OrdinalIgnoreCase))
                    {
                        entity.retentionPeriodHardCopy = 0;
                        entity.retentionPeriodElectronic = 0;
                        entity.destructionMethodHardCopy = emptyDash;
                        entity.destructionMethodElectronic = emptyDash;

                        entity.destructionPeriodHardMonths = null;
                        entity.destructionPeriodElecMonths = null;
                        entity.destrucdateHard = null;
                        entity.destrucdateElec = null;
                    }
                    else
                    {
                        int ParseRetention(string raw)
                        {
                            if (string.IsNullOrWhiteSpace(raw)) return systemRetentionMonths;
                            var m = System.Text.RegularExpressions.Regex.Match(raw, @"\d+");
                            if (!m.Success) return systemRetentionMonths;
                            int n = int.Parse(m.Value);
                            if (raw.Contains("ปี")) n *= 12;
                            else if (raw.Contains("วัน")) n = (int)Math.Round(n / 30.0);
                            return n;
                        }

                        entity.retentionPeriodHardCopy = ParseRetention(GetCell(colRetentionHard));
                        entity.retentionPeriodElectronic = ParseRetention(GetCell(colRetentionElec));

                        entity.destructionMethodHardCopy = colDestructMethodHard >= 0 && !string.IsNullOrWhiteSpace(GetCell(colDestructMethodHard)) ? GetCell(colDestructMethodHard) : emptyDash;
                        entity.destructionMethodElectronic = colDestructMethodElec >= 0 && !string.IsNullOrWhiteSpace(GetCell(colDestructMethodElec)) ? GetCell(colDestructMethodElec) : emptyDash;

                        // Parse destruction cycle from Excel to months
                        string rawHardCycle = colDestructCycleHard >= 0 ? GetCell(colDestructCycleHard) : "";
                        var hardCycle = ParseDestructionCycle(rawHardCycle);
                        entity.destructionPeriodHardMonths = hardCycle;
                        entity.destrucdateHard = CalculateDestructionDate(entity.documentDate, entity.retentionPeriodHardCopy, hardCycle);

                        string rawElecCycle = colDestructCycleElec >= 0 ? GetCell(colDestructCycleElec) : "";
                        var elecCycle = ParseDestructionCycle(rawElecCycle);
                        entity.destructionPeriodElecMonths = elecCycle;
                        entity.destrucdateElec = CalculateDestructionDate(entity.documentDate, entity.retentionPeriodElectronic, elecCycle);
                    }

                    foreach (var prop in typeof(DataRegistration).GetProperties().Where(p => p.PropertyType == typeof(string)))
                    {
                        if (prop.Name.Equals("Id", StringComparison.OrdinalIgnoreCase) ||
                            prop.Name.Equals("ropaId", StringComparison.OrdinalIgnoreCase))
                            continue;

                        var currentVal = prop.GetValue(entity) as string;
                        if (string.IsNullOrWhiteSpace(currentVal)) prop.SetValue(entity, emptyDash);
                    }

                    if (string.Equals(entity.dataRole, globalRoleUser, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!string.IsNullOrWhiteSpace(entity.associatedOwnerDept) && entity.associatedOwnerDept.Trim() != emptyDash)
                        {
                            var cleanDepts = entity.associatedOwnerDept
                                .Split(new[] { ",", "，", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries)
                                .Select(d => d.Trim()).Where(d => !string.IsNullOrEmpty(d) && d != emptyDash);
                            entity.associatedOwnerDept = string.Join(", ", cleanDepts);
                        }
                    }
                    else entity.associatedOwnerDept = emptyDash;

                    preparedItems.Add(entity);
                }
                catch (Exception exRow)
                {
                    _logger.LogError(exRow, "[Excel Import Error at Row {RowIndex}]", rowIndex);
                }
            });

            var listToInsert = preparedItems.ToList();
            successCount = listToInsert.Count;

            int batchSize = 50000;
            var insertOptions = new InsertManyOptions { IsOrdered = false };
            for (int i = 0; i < successCount; i += batchSize)
            {
                var batch = listToInsert.Skip(i).Take(batchSize).ToList();
                await _registrationCollection.InsertManyAsync(batch, insertOptions);
            }

            var syncMap = deptStartSeqs
                .Where(k => !string.IsNullOrEmpty(k.Key.Dept))
                .ToDictionary(k => (k.Key.Dept, k.Key.Year), v => v.Value);
            await _repository.UpdateSequenceSync(syncMap);

            string logDeptStr = string.IsNullOrWhiteSpace(targetDepartment) ? "GEN" : targetDepartment.Trim();
            string assetPrefix = logDeptStr.Trim().ToUpperInvariant();
            int nextSeq = _repository.GetNextSequence(assetPrefix, DateTime.UtcNow.Year);
            string descText = $"นำเข้าไฟล์ Excel สำเร็จ จำนวนทั้งหมด: {successCount} รายการ";

            var logEntity = new BsonDocument
            {
                { "assetId", $"{assetPrefix}-{nextSeq:D4}" },
                { "oldValue", emptyDash },
                { "newValue", $"Imported {successCount} documents" },
                { "user", string.IsNullOrWhiteSpace(owner) ? "System" : owner },
                { "activity", "Excel Bulk Import" },
                { "pageFunction", "Registration" },
                { "result", "Success" },
                { "remark", descText },
                { "timestamp", DateTime.UtcNow },
                { "department", string.IsNullOrWhiteSpace(targetDepartment) ? BsonNull.Value : (BsonValue)targetDepartment }
            };

            await _activityLogCollection.InsertOneAsync(logEntity);
            return $"บันทึกสำเร็จ: {successCount} รายการ";
        }

        public async Task<BulkImportResponse> ProcessBulkImport(BulkImportRequest request)
        {
            var response = new BulkImportResponse
            {
                BatchId = Guid.NewGuid().ToString(),
                UploadTickets = new List<UploadTicket>()
            };

            var entitiesToInsert = new List<DataRegistration>();
            var sequenceCache = new Dictionary<(string Dept, int Year), int>();

            int systemRetentionMonths = int.Parse(GetConfigValue("Default_RetentionPeriodMonths", "12"));
            string emptyDash = GetConfigValue("Default_EmptyDash", "-");

            foreach (var file in request.Files)
            {
                var userDepartment = string.IsNullOrWhiteSpace(request.Department) ? "SYSTEM-BULK" : request.Department;
                int fileRetentionPeriod = file.RetentionPeriod > 0 ? file.RetentionPeriod : systemRetentionMonths;
                int cleanYear = request.SelectedYear;
                var docDate = new DateTime(cleanYear, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                var prefix = userDepartment.Trim().ToUpperInvariant();

                var cacheKey = (userDepartment, cleanYear);
                if (!sequenceCache.TryGetValue(cacheKey, out int currentSeq))
                {
                    int dbSeq = _repository.GetNextSequence(userDepartment, cleanYear);
                    currentSeq = dbSeq <= 0 ? 1 : dbSeq;
                    sequenceCache[cacheKey] = currentSeq;
                }
                else
                {
                    currentSeq++;
                    sequenceCache[cacheKey] = currentSeq;
                }

                var mCode = $"{prefix}-{cleanYear}-{currentSeq:D3}";

                var pendingEntity = new DataRegistration
                {
                    createdAt = DateTime.UtcNow,
                    updatedAt = DateTime.UtcNow,
                    makerName = request.Owner,
                    departMent = userDepartment,
                    sequenceNumber = currentSeq,
                    ropaId = Guid.NewGuid().ToString()[..8].ToUpper(),
                    makerCode = mCode,
                    documentName = file.FileName,
                    documentType = "Electronic",
                    hasCopies = "No",
                    dataDescription = $"จองพื้นที่จัดเก็บผ่านระบบ Bulk Import สำหรับปี {cleanYear} โดยฝ่าย {userDepartment}",
                    purPose = "จัดเก็บ Logs ไฟล์แนบอิเล็กทรอนิกส์ก้อนใหญ่เพื่อใช้สำรองประวัติการใช้งานระบบ",
                    classificationLevel = "ข้อมูลทั่วไป",
                    classificationReason = "ข้อมูลระบบปฏิบัติการเชิงโครงสร้างภายในคลังข้อมูล",
                    dataRole = "Data Owner",
                    associatedOwnerDept = emptyDash,
                    acquisitionMethod = "Bulk Import",
                    sourceFrom = "System",
                    storageSystemsCmdb = new List<string>(),
                    retentionPeriodHardCopy = 0,
                    retentionPeriodElectronic = fileRetentionPeriod,
                    validateStatus = "MA01",
                    documentDate = docDate
                };

                entitiesToInsert.Add(pendingEntity);

                response.UploadTickets.Add(new UploadTicket
                {
                    DataId = pendingEntity.Id ?? string.Empty,
                    FileName = file.FileName,
                    TargetUploadUrl = $"https://internal-storage.corp/upload/{response.BatchId}/{file.FileName}"
                });
            }

            if (entitiesToInsert.Any())
            {
                var writeModels = entitiesToInsert.Select(x => new InsertOneModel<DataRegistration>(x)).ToList();
                await _repository.BulkWriteRegistrationsAsync(writeModels);
            }

            var syncMap = sequenceCache.ToDictionary(k => (k.Key.Dept, k.Key.Year), v => v.Value);
            await _repository.UpdateSequenceSync(syncMap);

            try
            {
                string bulkDept = string.IsNullOrWhiteSpace(request.Department) ? "SYSTEM-BULK" : request.Department.Trim();
                string bulkPrefix = bulkDept.Trim().ToUpperInvariant();
                int bulkSeq = _repository.GetNextSequence(bulkPrefix, DateTime.UtcNow.Year);
                string properAssetId = $"{bulkPrefix}-{bulkSeq:D4}";

                var logEntity = new BsonDocument
                {
                    { "assetId", properAssetId },
                    { "oldValue", "-" },
                    { "newValue", $"Bulk Uploaded {entitiesToInsert.Count} files" },
                    { "user", request.Owner ?? "System" },
                    { "activity", "API Bulk Import" },
                    { "pageFunction", "Registration" },
                    { "result", "Success" },
                    { "remark", $"ผู้ใช้งาน {request.Owner} นำเข้าข้อมูลแบบ Bulk ร่วมกับไฟล์แนบสำเร็จ จำนวน {entitiesToInsert.Count} รายการ แฟ้มสังกัด {request.Department}" },
                    { "timestamp", DateTime.UtcNow },
                    { "department", bulkDept },

                    // Legacy PascalCase fields
                    { "DataId", properAssetId },
                    { "ActionBy", request.Owner ?? "System" },
                    { "ActionName", "API Bulk Import" },
                    { "ModuleName", "Registration" },
                    { "Status", "Success" },
                    { "Description", $"ผู้ใช้งาน {request.Owner} นำเข้าข้อมูลแบบ Bulk ร่วมกับไฟล์แนบสำเร็จ จำนวน {entitiesToInsert.Count} รายการ แฟ้มสังกัด {request.Department}" },
                    { "Timestamp", DateTime.UtcNow }
                };
                await _activityLogCollection.InsertOneAsync(logEntity);
            }
            catch (Exception exLog)
            {
                _logger.LogError(exLog, "[AuditLog Bulk Import Error]");
            }

            return response;
        }

        public byte[] GenerateExcelReport()
        {
            var safeData = _repository.GetFilter(x => x.validateStatus != "MA01", limit: 1000);
            using (var package = new OfficeOpenXml.ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Data_Classification_Report");
                worksheet.Cells[1, 1].Value = "รหัสทะเบียนข้อมูล";
                worksheet.Cells[1, 2].Value = "Login Name";
                worksheet.Cells[1, 3].Value = "Document Date";
                worksheet.Cells[1, 4].Value = "Validate Status";
                worksheet.Cells[1, 5].Value = "1. ชื่อเอกสาร/ข้อมูล";

                int row = 2;
                foreach (var item in safeData)
                {
                    worksheet.Cells[row, 1].Value = item.makerCode;
                    worksheet.Cells[row, 2].Value = item.makerName;
                    worksheet.Cells[row, 3].Value = item.documentDate?.ToString("yyyy-MM-dd HH:mm:ss") ?? item.createdAt?.ToString("yyyy-MM-dd HH:mm:ss");
                    worksheet.Cells[row, 4].Value = GetStatusDescription(item.validateStatus);
                    worksheet.Cells[row, 5].Value = item.documentName;
                    row++;
                }

                if (worksheet.Dimension != null)
                {
                    worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                }
                return package.GetAsByteArray();
            }
        }

        public List<DataClassInfo> SearchRegistrations(QueryParameters queryParams)
        {
            return _repository.SearchRegistrations(queryParams).ToList();
        }

        public DataClassObjectDetail? GetRegistrationById(string id)
        {
            var entity = _repository.GetById(id);
            if (entity == null) return null;

            return new DataClassObjectDetail
            {
                id = entity.Id ?? string.Empty,
                makerName = entity.makerName,
                department = entity.departMent,
                ropaId = entity.ropaId,
                makerCode = entity.makerCode,
                checkerName = entity.checkerName,
                buHeadName = entity.buHeadName,
                sequenceNumber = entity.sequenceNumber,
                year = entity.year,
                documentName = entity.documentName,
                validateStatus = entity.validateStatus,
                dataDescription = entity.dataDescription,
                purpose = entity.purPose,
                classificationLevel = entity.classificationLevel,
                createdAt = entity.createdAt,
                updatedAt = entity.updatedAt,
                documentType = entity.documentType,
                hasCopies = entity.hasCopies,
                classificationReason = entity.classificationReason,
                dataRole = entity.dataRole,
                associatedOwnerDept = entity.associatedOwnerDept,
                acquisitionMethod = entity.acquisitionMethod,
                sourceFrom = entity.sourceFrom,

                // Storage fields
                storageMethodHardCopy = entity.storageMethodHardCopy,
                storageMethodElectronic = entity.storageMethodElectronic,
                storageLocationHardCopy = entity.storageLocationHardCopy,
                storageLocationElectronic = entity.storageLocationElectronic,
                copyDetailHardCopy = entity.copyDetailHardCopy,
                copyDetailElectronic = entity.copyDetailElectronic,
                storageSystemsCmdb = entity.storageSystemsCmdb ?? new List<string>(),

                retentionPeriodHardCopy = entity.retentionPeriodHardCopy,
                retentionPeriodElectronic = entity.retentionPeriodElectronic,

                destructionPeriodHardMonths = entity.destructionPeriodHardMonths,
                destructionPeriodElecMonths = entity.destructionPeriodElecMonths,
                destrucdateHard = entity.destrucdateHard,
                destrucdateElec = entity.destrucdateElec,

                accessMeasureHardCopy = entity.accessMeasureHardCopy,
                accessMeasureElectronic = entity.accessMeasureElectronic,
                accessLimitHardCopy = entity.accessLimitHardCopy,
                accessLimitElectronic = entity.accessLimitElectronic,

                internalForwardHardCopy = entity.internalForwardHardCopy,
                internalForwardElectronic = entity.internalForwardElectronic,
                isDisclosedExternallyHardCopy = entity.isDisclosedExternallyHardCopy,
                isDisclosedExternallyElectronic = entity.isDisclosedExternallyElectronic,

                externalReceiverName = entity.externalReceiverName,
                disclosurePurpose = entity.disclosurePurpose,
                disclosureChannel = entity.disclosureChannel,
                disclosureEmailSender = entity.disclosureEmailSender,

                destructionMethodHardCopy = entity.destructionMethodHardCopy,
                destructionMethodElectronic = entity.destructionMethodElectronic,

                documentDate = entity.documentDate,
                remark = entity.remark
            };
        }

        public async Task<List<object>> GetRegistrationHistoryAsync(string documentId)
        {
            if (string.IsNullOrEmpty(documentId)) return new List<object>();

            try
            {
                var entity = _repository.GetById(documentId.Trim());

                var targetIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (!string.IsNullOrWhiteSpace(documentId)) targetIds.Add(documentId.Trim());
                if (!string.IsNullOrWhiteSpace(entity?.Id)) targetIds.Add(entity.Id.Trim());
                if (!string.IsNullOrWhiteSpace(entity?.makerCode)) targetIds.Add(entity.makerCode.Trim());
                if (!string.IsNullOrWhiteSpace(entity?.ropaId)) targetIds.Add(entity.ropaId.Trim());

                if (entity != null)
                {
                    string logAssetId = GetAssetIdForLog(entity);
                    if (!string.IsNullOrWhiteSpace(logAssetId)) targetIds.Add(logAssetId.Trim());

                    string dept = !string.IsNullOrWhiteSpace(entity.departMent) ? entity.departMent.Trim().ToUpperInvariant() : "GEN";
                    if (entity.sequenceNumber > 0)
                    {
                        targetIds.Add($"{dept}-{entity.sequenceNumber:D4}");
                        targetIds.Add($"{dept}-{entity.sequenceNumber:D3}");
                        targetIds.Add($"{dept}-{entity.sequenceNumber}");
                    }

                    if (!string.IsNullOrWhiteSpace(entity.makerCode))
                    {
                        var parts = entity.makerCode.Split('-');
                        if (parts.Length >= 2 && int.TryParse(parts[^1], out int seq))
                        {
                            targetIds.Add($"{parts[0].ToUpperInvariant()}-{seq:D4}");
                            targetIds.Add($"{parts[0].ToUpperInvariant()}-{seq:D3}");
                            targetIds.Add($"{parts[0].ToUpperInvariant()}-{seq}");
                        }
                    }
                }

                var builder = Builders<BsonDocument>.Filter;
                var orFilters = new List<FilterDefinition<BsonDocument>>();

                foreach (var target in targetIds)
                {
                    if (string.IsNullOrWhiteSpace(target)) continue;

                    string escaped = System.Text.RegularExpressions.Regex.Escape(target);

                    orFilters.Add(builder.Regex("assetId", new BsonRegularExpression($"^{escaped}$", "i")));
                    orFilters.Add(builder.Regex("AssetId", new BsonRegularExpression($"^{escaped}$", "i")));
                    orFilters.Add(builder.Regex("remark", new BsonRegularExpression(escaped, "i")));
                    orFilters.Add(builder.Regex("Remark", new BsonRegularExpression(escaped, "i")));
                }

                if (entity != null && !string.IsNullOrWhiteSpace(entity.documentName) && entity.documentName.Length >= 3)
                {
                    string escapedDocName = System.Text.RegularExpressions.Regex.Escape(entity.documentName.Trim());
                    orFilters.Add(builder.Regex("remark", new BsonRegularExpression(escapedDocName, "i")));
                    orFilters.Add(builder.Regex("Remark", new BsonRegularExpression(escapedDocName, "i")));
                }

                var filter = orFilters.Count > 0 ? builder.Or(orFilters) : builder.Empty;
                var sort = Builders<BsonDocument>.Sort.Ascending("timestamp").Ascending("Timestamp").Ascending("date");

                var logs = await _activityLogCollection.Find(filter).Sort(sort).ToListAsync();

                var historyList = new List<object>();
                foreach (var log in logs)
                {
                    string logUser = log.Contains("user") && !log["user"].IsBsonNull ? log["user"].ToString()!
                                   : (log.Contains("User") && !log["User"].IsBsonNull ? log["User"].ToString()! : "System");

                    string logActivity = log.Contains("activity") && !log["activity"].IsBsonNull ? log["activity"].ToString()!
                                       : (log.Contains("Activity") && !log["Activity"].IsBsonNull ? log["Activity"].ToString()! : "-");

                    string logOldValue = log.Contains("oldValue") && !log["oldValue"].IsBsonNull ? log["oldValue"].ToString()!
                                       : (log.Contains("OldValue") && !log["OldValue"].IsBsonNull ? log["OldValue"].ToString()! : "-");

                    string logNewValue = log.Contains("newValue") && !log["newValue"].IsBsonNull ? log["newValue"].ToString()!
                                       : (log.Contains("NewValue") && !log["NewValue"].IsBsonNull ? log["NewValue"].ToString()! : "-");

                    string logResult = log.Contains("result") && !log["result"].IsBsonNull ? log["result"].ToString()!
                                     : (log.Contains("Result") && !log["Result"].IsBsonNull ? log["Result"].ToString()! : "Success");

                    string logPage = log.Contains("pageFunction") && !log["pageFunction"].IsBsonNull ? log["pageFunction"].ToString()!
                                   : (log.Contains("PageFunction") && !log["PageFunction"].IsBsonNull ? log["PageFunction"].ToString()! : "Registration");

                    string logDept = log.Contains("department") && !log["department"].IsBsonNull ? log["department"].ToString()!
                                   : (log.Contains("Department") && !log["Department"].IsBsonNull ? log["Department"].ToString()! : "-");

                    string logRemark = log.Contains("remark") && !log["remark"].IsBsonNull ? log["remark"].ToString()!
                                     : (log.Contains("Remark") && !log["Remark"].IsBsonNull ? log["Remark"].ToString()! : "-");

                    DateTime logTimestamp = log.Contains("timestamp") && !log["timestamp"].IsBsonNull ? log["timestamp"].ToUniversalTime()
                                          : (log.Contains("Timestamp") && !log["Timestamp"].IsBsonNull ? log["Timestamp"].ToUniversalTime()
                                          : (log.Contains("date") && !log["date"].IsBsonNull ? log["date"].ToUniversalTime() : DateTime.UtcNow));

                    string actionType = "Activity";
                    if (logActivity.Contains("Submit", StringComparison.OrdinalIgnoreCase) || logActivity.Contains("สร้าง", StringComparison.OrdinalIgnoreCase))
                        actionType = "Submit";
                    else if (logActivity.Contains("Approve", StringComparison.OrdinalIgnoreCase) || logActivity.Contains("อนุมัติ", StringComparison.OrdinalIgnoreCase))
                        actionType = "Approve";
                    else if (logActivity.Contains("Return", StringComparison.OrdinalIgnoreCase) || logActivity.Contains("ส่งกลับ", StringComparison.OrdinalIgnoreCase) || logActivity.Contains("ส่งคืน", StringComparison.OrdinalIgnoreCase))
                        actionType = "Return";
                    else if (logActivity.Contains("Reject", StringComparison.OrdinalIgnoreCase) || logActivity.Contains("ปฏิเสธ", StringComparison.OrdinalIgnoreCase))
                        actionType = "Reject";
                    else if (logActivity.Contains("Upload", StringComparison.OrdinalIgnoreCase) || logActivity.Contains("แนบ", StringComparison.OrdinalIgnoreCase))
                        actionType = "Upload Evidence";

                    historyList.Add(new
                    {
                        user = logUser,
                        actionBy = logUser,
                        activity = logActivity,
                        action = actionType,
                        oldValue = logOldValue,
                        newValue = logNewValue,
                        result = logResult,
                        pageFunction = logPage,
                        department = logDept,
                        remark = logRemark,
                        timestamp = logTimestamp.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
                    });
                }

                return historyList;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[GetRegistrationHistoryAsync Error]: {ex.Message}");
                return new List<object>();
            }
        }

        public async Task<object> DeleteRegistration(string id)
        {
            return await DeleteData(id);
        }

        public async Task<bool> CheckerApproveRegistration(string id, string? approverName)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var entity = _repository.GetById(id);
            if (entity == null) return false;

            string oldStatus = entity.validateStatus;
            string targetStatus = "BU01";

            if (!IsValidTransition(oldStatus, targetStatus)) return false;

            entity.validateStatus = targetStatus;
            entity.updatedAt = DateTime.UtcNow;
            _repository.Update(entity);

            await _auditLogService.LogActivityAsync(GetAssetIdForLog(entity), oldStatus, entity.validateStatus, approverName!, "Registration Approved by Checker", "Registration", "Success", "Checker ตรวจสอบผ่าน ส่งต่อให้ BU Head อนุมัติรับเข้าคลัง", department: entity.departMent, snapshotData: entity.ToBsonDocument());
            return true;
        }

        public async Task<bool> BuHeadApproveRegistration(string id, string? approverName)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var entity = _repository.GetById(id);
            if (entity == null) return false;

            string oldStatus = entity.validateStatus;
            string targetStatus = "BU02";

            if (!IsValidTransition(oldStatus, targetStatus)) return false;

            entity.validateStatus = targetStatus;
            entity.updatedAt = DateTime.UtcNow;
            _repository.Update(entity);

            await _auditLogService.LogActivityAsync(GetAssetIdForLog(entity), oldStatus, entity.validateStatus, approverName!, "Registration Approved by BU Head", "Registration", "Success", "BU Head อนุมัติรับเอกสารเข้าคลังอย่างเป็นทางการ", department: entity.departMent, snapshotData: entity.ToBsonDocument());
            return true;
        }

        public async Task<bool> RejectRegistration(string id, string? approverName, string? approverRole, string rejectReason)
        {
            var entity = _repository.GetById(id);
            if (entity == null) return false;

            string oldStatus = entity.validateStatus;
            string newStatus = approverRole!.Equals("Checker", StringComparison.OrdinalIgnoreCase)
                ? "CK02"
                : "BU03";

            if (!IsValidTransition(oldStatus, newStatus)) return false;

            entity.validateStatus = newStatus;
            entity.updatedAt = DateTime.UtcNow;
            entity.remark = rejectReason;
            _repository.Update(entity);

            await _auditLogService.LogActivityAsync(GetAssetIdForLog(entity), oldStatus, newStatus, approverName!, $"Reject Registration ({approverRole})", "Registration", "Rejected", rejectReason, department: entity.departMent, snapshotData: entity.ToBsonDocument());
            return true;
        }

        public async Task<bool> ReturnToMaker(string id, string? approverName, string? approverRole, string returnReason)
        {
            var entity = _repository.GetById(id);
            if (entity == null) return false;

            string oldStatus = entity.validateStatus;
            string newStatus = approverRole!.Equals("Checker", StringComparison.OrdinalIgnoreCase)
                ? "MA02"
                : "MA03";

            if (!IsValidTransition(oldStatus, newStatus)) return false;

            entity.validateStatus = newStatus;
            entity.updatedAt = DateTime.UtcNow;
            entity.remark = returnReason;
            _repository.Update(entity);

            await _auditLogService.LogActivityAsync(GetAssetIdForLog(entity), oldStatus, newStatus, approverName!, $"Return to Maker ({approverRole})", "Registration", "Returned", returnReason, department: entity.departMent, snapshotData: entity.ToBsonDocument());
            return true;
        }

        public async Task<object> ProcessWorkflowActionAsync(string id, string actionType, string remark, string actionBy)
        {
            var entity = _repository.GetById(id);
            if (entity == null) throw new Exception("ไม่พบข้อมูลเอกสารคลังลงทะเบียนที่ระบุ");

            string oldStatus = entity.validateStatus ?? "-";
            string targetStatus = oldStatus;
            string actionDescription = "";

            switch (actionType)
            {
                case "CheckerReturn":
                    targetStatus = "MA02";
                    actionDescription = $"Checker ({actionBy}) ส่งคืนข้อมูลให้แก้ไขเนื่องจาก: {remark}";
                    break;

                case "CheckerReject":
                    targetStatus = "CK02";
                    actionDescription = $"Checker ({actionBy}) ปฏิเสธคำขอข้อมูลเนื่องจาก: {remark}";
                    break;

                case "BuHeadReturn":
                    targetStatus = "MA03";
                    actionDescription = $"BU Head ({actionBy}) ส่งคืนข้อมูลให้แก้ไขเนื่องจาก: {remark}";
                    break;

                case "BuHeadReject":
                    targetStatus = "BU03";
                    actionDescription = $"BU Head ({actionBy}) ปฏิเสธคำขอข้อมูลเนื่องจาก: {remark}";
                    break;

                default:
                    throw new Exception("ระบุประเภท Action สำหรับ Workflow ไม่ถูกต้อง");
            }

            if (!IsValidTransition(oldStatus, targetStatus))
            {
                throw new InvalidOperationException($"ไม่สามารถเปลี่ยนสถานะคำขอรหัส {entity.makerCode} จากสถานะ {oldStatus} เป็น {targetStatus} ได้");
            }

            if (entity.validateStatus != targetStatus)
            {
                entity.validateStatus = targetStatus;
                entity.updatedAt = DateTime.UtcNow;
                entity.remark = remark;

                _repository.Update(entity);

                try
                {
                    await _auditLogService.LogActivityAsync(
                        GetAssetIdForLog(entity),
                        $"{oldStatus}",
                        $"{targetStatus}, Remark:{remark}",
                        actionBy,
                        actionType,
                        "Registration",
                        targetStatus.StartsWith("REJ", StringComparison.OrdinalIgnoreCase) ? "Rejected" : "Success",
                        actionDescription,
                        department: entity.departMent,
                        snapshotData: entity.ToBsonDocument()
                    );
                }
                catch (Exception exLog)
                {
                    _logger.LogError(exLog, "[AuditLog Workflow Error]");
                }
            }

            return new
            {
                id = id,
                previousStatus = oldStatus,
                currentStatus = targetStatus,
                updatedAt = entity.updatedAt
            };
        }

        public async Task<bool> SubmitToChecker(string id, string makerName)
        {
            var entity = _repository.GetById(id);
            if (entity == null) return false;

            string oldStatus = entity.validateStatus;
            string targetStatus = "CK01";

            if (!IsValidTransition(oldStatus, targetStatus)) return false;

            entity.validateStatus = targetStatus;
            entity.updatedAt = DateTime.UtcNow;
            _repository.Update(entity);

            await _auditLogService.LogActivityAsync(GetAssetIdForLog(entity), oldStatus, entity.validateStatus, makerName, "Registration Submitted to Checker", "Registration", "Success", "Maker ส่งเอกสารให้ Checker ตรวจสอบ", department: entity.departMent, snapshotData: entity.ToBsonDocument());

            return true;
        }

        public async Task<int> CloneDataMultipleAsync(List<string> sourceIds, int targetYear, string currentUser)
        {
            if (sourceIds == null || !sourceIds.Any())
                return 0;

            int clonedCount = 0;
            var currentDateTime = DateTime.UtcNow;

            foreach (var sourceId in sourceIds)
            {
                var source = _repository.GetById(sourceId);
                if (source == null) continue;

                var department = source.departMent ?? "XXXX";

                var seq = _repository.GetNextSequence(department, targetYear);

                var clone = MongoDB.Bson.Serialization.BsonSerializer.Deserialize<DataRegistration>(source.ToBson());

                clone.Id = MongoDB.Bson.ObjectId.GenerateNewId().ToString();
                clone.createdAt = currentDateTime;
                clone.updatedAt = currentDateTime;
                clone.makerName = currentUser;

                clone.year = targetYear;
                clone.sequenceNumber = seq;
                clone.hasCopies = source.hasCopies; // เก็บค่าเดิมจากต้นฉบับ

                if (source.documentDate.HasValue)
                {
                    int month = source.documentDate.Value.Month;
                    int day = source.documentDate.Value.Day;
                    int daysInMonth = DateTime.DaysInMonth(targetYear, month);
                    int safeDay = Math.Min(day, daysInMonth);
                    clone.documentDate = new DateTime(targetYear, month, safeDay);
                }
                else
                {
                    clone.documentDate = new DateTime(targetYear, 1, 1);
                }

                clone.destrucdateHard = CalculateDestructionDate(clone.documentDate, clone.retentionPeriodHardCopy, clone.destructionPeriodHardMonths);
                clone.destrucdateElec = CalculateDestructionDate(clone.documentDate, clone.retentionPeriodElectronic, clone.destructionPeriodElecMonths);

                clone.ropaId = source.ropaId + "-CLONE";
                clone.documentName = source.documentName + " (สำเนา)";
                clone.validateStatus = "MA01";
                clone.acquisitionMethod = source.acquisitionMethod ?? "Clone";
                clone.remark = null;

                clone.makerCode = !string.IsNullOrWhiteSpace(currentUser) ? currentUser : source.makerCode;
                clone.checkerName = source.checkerName ?? "-";
                clone.buHeadName = source.buHeadName ?? "-";

                await _repository.InsertAsync(clone);

                await _auditLogService.LogActivityAsync(
                    GetAssetIdForLog(clone), $"Cloned from {sourceId}", "",
                    currentUser, "Clone Data",
                    "Registration", "Success",
                    $"คัดลอกข้อมูลจาก {source.makerCode} -> {clone.makerCode} (ไปยังปี {targetYear})",
                    department: clone.departMent
                );

                clonedCount++;
            }

            return clonedCount;
        }

        public async Task<string> SendToCheckerAndNotiById(string id, string makerName)
        {
            if (string.IsNullOrEmpty(id)) return "fail";

            try
            {
                string displayName = !string.IsNullOrWhiteSpace(makerName) ? makerName.Trim() : "System";

                var isSubmitted = await SubmitToChecker(id, displayName);
                if (!isSubmitted) return "fail";

                return "pass";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[Error SendToCheckerAndNoti]");
                return "fail";
            }
        }

        public List<DataClassInfo> GetViewInbox(string? checkCode, string? buHeadCode, string? status)
        {
            var builder = Builders<DataRegistration>.Filter;

            var hiddenStatuses = new[] { "DESTROYED", "Deleted" };
            var filter = builder.Nin(x => x.validateStatus, hiddenStatuses);

            if (!string.IsNullOrEmpty(checkCode))
            {
                filter &= builder.Regex(x => x.ropaId, new MongoDB.Bson.BsonRegularExpression($"^{checkCode.Trim()}$", "i"));
            }
            if (!string.IsNullOrEmpty(buHeadCode))
            {
                filter &= builder.Regex(x => x.departMent, new MongoDB.Bson.BsonRegularExpression($"^{buHeadCode.Trim()}$", "i"));
            }
            if (!string.IsNullOrEmpty(status))
            {
                filter &= builder.Eq(x => x.validateStatus, status.ToUpperInvariant().Trim());
            }

            var projection = Builders<DataRegistration>.Projection.Expression(x => new DataClassInfo
            {
                id = x.Id!,
                makerName = x.makerName,
                department = x.departMent,
                ropaId = x.ropaId,
                makerCode = x.makerCode,
                documentName = x.documentName,
                validateStatus = x.validateStatus,
                updatedAt = x.updatedAt
            });

            var result = _registrationCollection.Find(filter)
                                   .Project(projection)
                                   .SortByDescending(x => x.updatedAt)
                                   .ToList();

            return result;
        }

        public DataClassInfo? GetByDataClassId(string dataClassId)
        {
            var entity = _repository.GetById(dataClassId);
            if (entity == null) return null;

            return new DataClassInfo
            {
                id = entity.Id ?? string.Empty,
                makerName = entity.makerName,
                department = entity.departMent,
                ropaId = entity.ropaId,
                makerCode = entity.makerCode,
                documentName = entity.documentName,
                validateStatus = entity.validateStatus,
                updatedAt = entity.updatedAt
            };
        }

        public List<api.Models.DataClassInfo> GetDestructionListByMaker(string makerCode)
        {
            if (string.IsNullOrEmpty(makerCode)) return new List<api.Models.DataClassInfo>();

            try
            {
                return _repository.GetDestructionListByMaker(makerCode).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[GetDestructionListByMaker Error]");
                return new List<api.Models.DataClassInfo>();
            }
        }

        public api.Models.DataClassInfo? GetDestructionById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            try
            {
                var entity = _repository.GetById(id);
                if (entity == null) return null;

                return new DataClassInfo
                {
                    id = entity.Id ?? string.Empty,
                    makerName = entity.makerName,
                    department = entity.departMent,
                    ropaId = entity.ropaId,
                    makerCode = entity.makerCode,
                    documentName = entity.documentName,
                    validateStatus = entity.validateStatus,
                    updatedAt = entity.updatedAt
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[GetDestructionById Error]");
                return null;
            }
        }

        private string GetConfigValue(string key, string defaultValue)
        {
            try
            {
                var filter = Builders<BsonDocument>.Filter.Eq("key", key);
                var config = _constantCollection.Find(filter).FirstOrDefault();
                if (config != null && config.Contains("value"))
                {
                    return config["value"].ToString() ?? defaultValue;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[GetConfigValue Error] key={Key}", key);
            }
            return defaultValue;
        }

        private string GetStatusDescription(string status)
        {
            if (string.IsNullOrWhiteSpace(status)) return "";

            string cleanStatus = status.Trim();
            string configKey = $"Status_{cleanStatus}";

            try
            {
                var filter = Builders<BsonDocument>.Filter.Eq("key", configKey);
                var config = _statusCollection.Find(filter).FirstOrDefault();

                if (config != null)
                {
                    if (config.Contains("description") && !string.IsNullOrWhiteSpace(config["description"].ToString()))
                    {
                        return config["description"].ToString()!;
                    }

                    if (config.Contains("value") && !string.IsNullOrWhiteSpace(config["value"].ToString()))
                    {
                        return config["value"].ToString()!;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[GetStatusDescription DB Error] status={Status}", status);
            }
            return cleanStatus;
        }

        public object GetPagedRegistrations(QueryParameters query)
        {
            int pageNumber = query.pageNumber.HasValue && query.pageNumber.Value > 0 ? query.pageNumber.Value : 1;
            int pageSize = query.pageSize.HasValue && query.pageSize.Value > 0 ? query.pageSize.Value : 10;
            int skip = (pageNumber - 1) * pageSize;

            var hiddenStatuses = new[] { "DESTROYED", "Deleted" };
            var filter = Builders<DataRegistration>.Filter.Nin(x => x.validateStatus, hiddenStatuses);

            var projection = Builders<DataRegistration>.Projection.Expression(x => new DataClassInfo
            {
                id = x.Id ?? string.Empty,
                makerName = x.makerName,
                department = x.departMent,
                ropaId = x.ropaId,
                makerCode = x.makerCode,
                documentName = x.documentName,
                documentType = x.documentType,
                dataRole = x.dataRole,
                validateStatus = x.validateStatus,
                createdAt = x.createdAt,
                updatedAt = x.updatedAt
            });

            var options = new FindOptions
            {
                AllowDiskUse = true
            };

            var items = _registrationCollection
                .Find(filter, options)
                .Project(projection)
                .Skip(skip)
                .Limit(pageSize)
                .ToList();

            long totalCount = _registrationCollection.CountDocuments(filter);

            return new
            {
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize),
                Data = items
            };
        }

        private string MapToYesNoDash(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "-";

            string cleanInput = input.Trim().ToLowerInvariant();

            if (cleanInput == "มี" || cleanInput == "ใช่" || cleanInput == "yes" || cleanInput == "y" || cleanInput == "true" || cleanInput == "1")
            {
                return "Yes";
            }

            if (cleanInput == "ไม่มี" || cleanInput == "ไม่ใช่" || cleanInput == "no" || cleanInput == "n" || cleanInput == "false" || cleanInput == "0")
            {
                return "No";
            }
            return "-";
        }

        private int? ParseDestructionCycle(string? excelValue)
        {
            if (string.IsNullOrWhiteSpace(excelValue) || excelValue == "-" || excelValue.Contains("ไม่มี"))
                return null;

            string text = excelValue.Trim().ToLower();

            if (text.Contains("10 ปี")) return 120;
            if (text.Contains("5 ปี")) return 60;
            if (text.Contains("4 ปี")) return 48;
            if (text.Contains("3 ปี")) return 36;
            if (text.Contains("2 ปี")) return 24;
            if (text.Contains("1 ปี") || text.Contains("รายปี") || text.Contains("ประจำปี") || text.Contains("ปี")) return 12;

            if (text.Contains("6 เดือน") || text.Contains("ครึ่งปี") || text.Contains("รายครึ่งปี")) return 6;
            if (text.Contains("3 เดือน") || text.Contains("ไตรมาส") || text.Contains("รายไตรมาส")) return 3;
            if (text.Contains("1 เดือน") || text.Contains("รายเดือน") || text.Contains("ประจำเดือน")) return 1;

            var match = System.Text.RegularExpressions.Regex.Match(text, @"\d+");
            if (match.Success) return int.Parse(match.Value);

            return null;
        }

        private DateTime? CalculateDestructionDate(DateTime? documentDate, int? retentionPeriodMonths, int? periodMonths)
        {
            if (documentDate == null || retentionPeriodMonths == null || retentionPeriodMonths == 0 || periodMonths == null || periodMonths <= 0)
                return null;

            DateTime expireDate = documentDate.Value.AddMonths(retentionPeriodMonths.Value);

            DateTime snapToFirstDay = new DateTime(expireDate.Year, expireDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            return snapToFirstDay.AddMonths(periodMonths.Value);
        }
    }
}