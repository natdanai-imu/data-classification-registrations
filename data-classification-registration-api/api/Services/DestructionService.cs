using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using api.Interfaces;
using api.Models;
using MongoDB.Bson;
using MongoDB.Driver;
using api.Models.datadestruction;

namespace api.Services
{
    public class DestructionService : IDestructionService
    {
        private readonly IRegistrationRepository _registrationRepo;
        private readonly IDestructionRepository _destructionRepo;
        private readonly IAuditLogService _auditLogService;
        private readonly IActivityLogService _activityLogService;
        private readonly IMongoCollection<BsonDocument>? _evidenceCollection;
        private readonly IMongoCollection<BsonDocument> _activityLogCollection;
        private readonly IMongoCollection<DataDestruction> _destructionCollection;
        private readonly IMongoCollection<DataRegistration> _registrationCollection;
        private readonly IMongoCollection<BsonDocument> _deletedDestructionCollection;
        private readonly IMongoCollection<BsonDocument>? _configDepartmentCollection;
        private readonly Dictionary<string, List<string>> _workflowTransitions;
        private readonly ILogger<DestructionService> _logger;

        // Helper: สร้าง filter หาโดย Id (ObjectId) หรือ RegistrationId
        // - ฟิลด์ registrationId ใน DB เก็บเป็น ObjectId (ไม่ใช่ string)
        // - id ที่รับอาจเป็น destruction _id หรือ registrationId (ทั้งคู่เป็น ObjectId hex)
        // ไม่ใช้ x.Id == id || x.RegistrationId == id เพราะ driver จะพยายามแปลง id เป็น ObjectId
        // ทำให้ throw ถ้า id เป็นค่า non-hex → 500
        private FilterDefinition<DataDestruction> ByIdOrRegistrationIdFilter(string id)
        {
            var filters = new List<FilterDefinition<DataDestruction>>();
            if (ObjectId.TryParse(id, out var oid))
            {
                filters.Add(Builders<DataDestruction>.Filter.Eq("_id", oid));
                filters.Add(Builders<DataDestruction>.Filter.Eq("registrationId", oid));
            }
            filters.Add(Builders<DataDestruction>.Filter.Eq("registrationId", id));
            return Builders<DataDestruction>.Filter.Or(filters);
        }

        public DestructionService(IRegistrationRepository registrationRepo, IDestructionRepository destructionRepo, IAuditLogService auditLogService, IActivityLogService activityLogService, IMongoDatabase database, ILogger<DestructionService> logger)
        {
            _registrationRepo = registrationRepo;
            _destructionRepo = destructionRepo;
            _auditLogService = auditLogService;
            _activityLogService = activityLogService;
            _configDepartmentCollection = database.GetCollection<BsonDocument>("department_level");
            _deletedDestructionCollection = database.GetCollection<BsonDocument>("deleted_destructions");
            _destructionCollection = database.GetCollection<DataDestruction>("destructions");
            _registrationCollection = database.GetCollection<DataRegistration>("registrations");
            _activityLogCollection = database.GetCollection<BsonDocument>("activityLogs");
            _logger = logger;

            try
            {
                _evidenceCollection = database.GetCollection<BsonDocument>("evidences");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[MongoDB Initial Error]: {ex.Message}");
            }

            // โหลด Workflow Transitions จาก workflow_status_configs ใน MongoDB
            _workflowTransitions = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var statusCol = database.GetCollection<BsonDocument>("workflow_status_configs");
                var statusDocs = statusCol.Find(Builders<BsonDocument>.Filter.Empty).ToList();
                foreach (var doc in statusDocs)
                {
                    string rawKey = doc.GetValue("key", "").ToString()!;
                    string statusCode = rawKey.StartsWith("Status_", StringComparison.OrdinalIgnoreCase)
                        ? rawKey.Substring(7)
                        : rawKey;
                    if (doc.Contains("allowedNextStatuses") && doc["allowedNextStatuses"].IsBsonArray)
                    {
                        _workflowTransitions[statusCode] = doc["allowedNextStatuses"].AsBsonArray
                            .Select(v => v.ToString()!).ToList();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[DestructionService] ไม่สามารถโหลด Workflow Transitions: {ex.Message}");
            }
        }

        /// <summary>ตรวจสอบว่าสามารถเปลี่ยน ValidateStatus จาก oldStatus ไป newStatus ได้หรือไม่ โดยอ้างอิงจาก MongoDB</summary>
        private bool IsValidTransition(string? oldStatus, string newStatus)
        {
            if (string.IsNullOrEmpty(oldStatus)) return false;
            if (_workflowTransitions.TryGetValue(oldStatus, out var allowed))
                return allowed.Contains(newStatus, StringComparer.OrdinalIgnoreCase);
            return false;
        }

        public async Task<CreateDestructionDto> SaveDestructionFormAsync(CreateDestructionDto input)
        {
            var destructionRecord = await _destructionCollection
                .Find(ByIdOrRegistrationIdFilter(input.id ?? input.registrationId ?? string.Empty))
                .FirstOrDefaultAsync();

            var registration = _registrationRepo.GetById(input.registrationId!);
            if (registration == null && destructionRecord == null)
            {
                throw new KeyNotFoundException("ไม่พบข้อมูลทะเบียนสารบบหลักที่ระบุ ไม่สามารถทำลายข้อมูลได้");
            }

            string mainStatus = (destructionRecord?.Status ?? "").Trim();
            string currentValidateStatus = (destructionRecord?.ValidateStatus ?? registration?.validateStatus ?? "").Trim();

            if (string.Equals(currentValidateStatus, "DS01", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("เอกสารอยู่ในสถานะรอ Checker ตรวจสอบ (DS01) ไม่สามารถแก้ไขข้อมูลได้");
            }

            bool isBatchExpiredOrOverdue =
                string.Equals(mainStatus, "Expired", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(mainStatus, "Overdue", StringComparison.OrdinalIgnoreCase);

            bool isValidValidateStatus =
                string.Equals(currentValidateStatus, "DS05", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(currentValidateStatus, "DS03", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(currentValidateStatus, "DS04", StringComparison.OrdinalIgnoreCase);

            if (!isBatchExpiredOrOverdue && !isValidValidateStatus)
            {
                throw new InvalidOperationException(
                    $"ไม่สามารถบันทึกหรือส่งคำขอทำลายได้ เนื่องจากสถานะเอกสารไม่ถูกต้อง " +
                    $"(Status: '{mainStatus}', ValidateStatus: '{currentValidateStatus}') " +
                    $"เอกสารต้องมีสถานะเป็น Expired หรือ Overdue และ ValidateStatus ต้องเป็น DS05 หรือสถานะส่งกลับแก้ไขเท่านั้น");
            }

            string? GetValidData(string? destructVal, string? regisVal)
            {
                if (!string.IsNullOrWhiteSpace(destructVal) && destructVal.Trim() != "-")
                    return destructVal.Trim();

                return !string.IsNullOrWhiteSpace(regisVal) ? regisVal.Trim() : "-";
            }

            string? resolvedDepartment = GetValidData(destructionRecord?.Department, registration?.departMent);
            string? resolvedMakerCode = GetValidData(destructionRecord?.MakerCode, registration?.makerCode);
            string? resolvedDocumentName = GetValidData(destructionRecord?.DocumentName, registration?.documentName);
            string? resolvedDocumentType = GetValidData(destructionRecord?.DocumentType, registration?.documentType);
            string? resolvedRopaId = GetValidData(destructionRecord?.RopaId, registration?.ropaId);

            // Destruction cycle months
            int? resolvedHardCopyCycle = destructionRecord?.DestructionPeriodHardMonths ?? registration?.destructionPeriodHardMonths;
            int? resolvedElectronicCycle = destructionRecord?.DestructionPeriodElecMonths ?? registration?.destructionPeriodElecMonths;

            if (string.Equals(resolvedDocumentType, "Both", StringComparison.OrdinalIgnoreCase))
            {
                if (resolvedElectronicCycle == null && resolvedHardCopyCycle != null)
                    resolvedElectronicCycle = resolvedHardCopyCycle;
                else if (resolvedHardCopyCycle == null && resolvedElectronicCycle != null)
                    resolvedHardCopyCycle = resolvedElectronicCycle;
            }

            string resolvedL1 = "";
            if (!string.IsNullOrEmpty(resolvedDepartment) && _configDepartmentCollection != null)
            {
                string currentDeptCode = resolvedDepartment;
                int safetyLoop = 10;

                while (!string.IsNullOrEmpty(currentDeptCode) && safetyLoop > 0)
                {
                    safetyLoop--;
                    var deptFilter = Builders<BsonDocument>.Filter.Eq("code", currentDeptCode);
                    var deptConfig = await _configDepartmentCollection.Find(deptFilter).FirstOrDefaultAsync();

                    if (deptConfig == null) break;

                    string currentLevel = deptConfig.Contains("level") ? deptConfig["level"].AsString : "";

                    string headCodeStr = deptConfig.Contains("headCode") ? deptConfig["headCode"].AsString :
                                         (deptConfig.Contains("parentCode") ? deptConfig["parentCode"].AsString : "");

                    if (string.Equals(currentLevel, "L1", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(headCodeStr))
                    {
                        resolvedL1 = deptConfig.Contains("code") ? deptConfig["code"].AsString : currentDeptCode;
                        break;
                    }

                    currentDeptCode = headCodeStr;
                }

                if (string.IsNullOrEmpty(resolvedL1))
                {
                    resolvedL1 = resolvedDepartment;
                }
            }

            int extractedYear = input.destructionDate.HasValue ? input.destructionDate.Value.Year : DateTime.UtcNow.Year;
            string targetId = destructionRecord?.Id ?? (!string.IsNullOrEmpty(input.id) ? input.id : ObjectId.GenerateNewId().ToString());
            string targetValidateStatus = "DS01";

            var destructionEntity = new CreateDestructionDto
            {
                id = targetId,
                createdAt = destructionRecord?.CreatedAt ?? DateTime.UtcNow,
                updatedAt = DateTime.UtcNow,
                registrationId = input.registrationId,
                lineManager = !string.IsNullOrEmpty(resolvedL1) ? resolvedL1 : (!string.IsNullOrEmpty(input.lineManager) ? input.lineManager : "L1"),

                department = resolvedDepartment,
                status = !string.IsNullOrEmpty(mainStatus) ? mainStatus : "Expired",
                validateStatus = targetValidateStatus,

                makerCode = resolvedMakerCode,
                documentName = resolvedDocumentName,
                documentType = resolvedDocumentType,
                ropaId = resolvedRopaId,

                destructionPeriodHardMonths = resolvedHardCopyCycle,
                destructionPeriodElecMonths = resolvedElectronicCycle,

                isExecuted = input.isExecuted,
                destructionDate = input.destructionDate,
                recordCount = input.recordCount,
                destructionMethod = input.destructionMethod,
                makerName = input.makerName,
                checkerName = input.checkerName,
                buHeadName = input.buHeadName,
                remark = !string.IsNullOrWhiteSpace(input.remark) ? input.remark : "-",
            };

            if (destructionRecord != null)
            {
                var updateDef = Builders<DataDestruction>.Update
                    .Set(x => x.IsExecuted, destructionEntity.isExecuted)
                    .Set(x => x.DestructionDate, destructionEntity.destructionDate)
                    .Set(x => x.RecordCount, destructionEntity.recordCount)
                    .Set(x => x.DestructionMethod, destructionEntity.destructionMethod)
                    .Set(x => x.MakerName, destructionEntity.makerName)
                    .Set(x => x.CheckerName, destructionEntity.checkerName)
                    .Set(x => x.BuHeadName, destructionEntity.buHeadName)
                    .Set(x => x.Remark, destructionEntity.remark)

                    .Set(x => x.ValidateStatus, targetValidateStatus)
                    .Set(x => x.Status, mainStatus)
                    .Set(x => x.Department, destructionEntity.department)
                    .Set(x => x.LineManager, destructionEntity.lineManager)
                    .Set(x => x.RopaId, destructionEntity.ropaId)

                    .Set(x => x.DestructionPeriodHardMonths, destructionEntity.destructionPeriodHardMonths)
                    .Set(x => x.DestructionPeriodElecMonths, destructionEntity.destructionPeriodElecMonths)

                    .Set(x => x.Year, extractedYear)
                    .Set(x => x.UpdatedAt, DateTime.UtcNow);

                await _destructionCollection.UpdateOneAsync(x => x.Id == destructionRecord.Id, updateDef);
            }
            else
            {
                var newRecordObj = new DataDestruction
                {
                    Id = destructionEntity.id,
                    RegistrationId = destructionEntity.registrationId,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    LineManager = destructionEntity.lineManager,
                    Department = destructionEntity.department,
                    MakerCode = destructionEntity.makerCode,
                    DocumentName = destructionEntity.documentName,
                    DocumentType = destructionEntity.documentType,

                    Status = mainStatus,
                    ValidateStatus = targetValidateStatus,

                    RopaId = destructionEntity.ropaId,

                    DestructionPeriodHardMonths = destructionEntity.destructionPeriodHardMonths,
                    DestructionPeriodElecMonths = destructionEntity.destructionPeriodElecMonths,

                    Year = extractedYear,
                    IsExecuted = destructionEntity.isExecuted,
                    DestructionDate = destructionEntity.destructionDate,
                    RecordCount = destructionEntity.recordCount,
                    DestructionMethod = destructionEntity.destructionMethod,
                    MakerName = !string.IsNullOrWhiteSpace(destructionEntity.makerName) ? destructionEntity.makerName : (registration?.makerName ?? "System"),
                    CheckerName = !string.IsNullOrWhiteSpace(destructionEntity.checkerName) ? destructionEntity.checkerName : (registration?.checkerName ?? "-"),
                    BuHeadName = !string.IsNullOrWhiteSpace(destructionEntity.buHeadName) ? destructionEntity.buHeadName : (registration?.buHeadName ?? "-"),
                    Remark = destructionEntity.remark
                };
                await _destructionCollection.InsertOneAsync(newRecordObj);
            }

            if (registration != null)
            {
                registration.validateStatus = targetValidateStatus;
                registration.updatedAt = DateTime.UtcNow;
                _registrationRepo.Update(registration);
            }

            // === บันทึกไฟล์หลักฐาน (Evidence Files) ลง collection evidences ===
            if (input.evidenceFiles != null && input.evidenceFiles.Any())
            {
                var allowedTypes = new[] { ".jpeg", ".jpg", ".png", ".pdf", ".doc", ".docx", ".xls", ".xlsx" };
                var evidenceList = new List<DestructionEvidence>();
                string resolvedMaker = !string.IsNullOrWhiteSpace(destructionEntity.makerName) ? destructionEntity.makerName : "System";

                foreach (var file in input.evidenceFiles)
                {
                    var ext = Path.GetExtension(file.fileName).ToLowerInvariant();
                    if (!string.IsNullOrEmpty(ext) && !allowedTypes.Contains(ext))
                    {
                        _logger.LogWarning($"[SaveDestructionFormAsync] ข้ามไฟล์ {file.fileName} เนื่องจากประเภทไม่ได้รับอนุญาต");
                        continue;
                    }

                    string cleanBase64 = file.base64Content ?? "";
                    if (cleanBase64.Contains(","))
                    {
                        cleanBase64 = cleanBase64.Substring(cleanBase64.IndexOf(",") + 1);
                    }
                    byte[] fileBytes = !string.IsNullOrEmpty(cleanBase64) ? Convert.FromBase64String(cleanBase64) : Array.Empty<byte>();

                    if (fileBytes.Length > 0)
                    {
                        evidenceList.Add(new DestructionEvidence
                        {
                            DestructionId = targetId,
                            FileName = Path.GetFileName(file.fileName),
                            FileData = fileBytes,
                            MimeType = file.mimeType ?? "application/octet-stream",
                            FileSize = file.fileSize > 0 ? file.fileSize : fileBytes.Length,
                            UploadedBy = resolvedMaker,
                            CreatedAt = DateTime.UtcNow
                        });
                    }
                }

                if (evidenceList.Any())
                {
                    await _destructionRepo.DeleteEvidenceByDestructionIdAsync(targetId);
                    await _destructionRepo.InsertManyEvidenceAsync(evidenceList);
                }
            }

            // === บันทึก Activity Logs ===
            string destructionDept = registration?.departMent ?? "-";
            await _auditLogService.LogActivityAsync(
                destructionEntity.makerCode ?? destructionEntity.id ?? "",
                currentValidateStatus,
                targetValidateStatus,
                destructionEntity.makerName ?? "",
                "Submit Destruction Form",
                "Destruction",
                "Success",
                $"Maker ({destructionEntity.makerName}) ยื่นคำขอทำลายข้อมูลสำหรับรหัส {destructionEntity.makerCode}",
                department: destructionDept,
                snapshotData: registration?.ToBsonDocument()
            );

            return destructionEntity;
        }

        public async Task<bool> UploadDestructionEvidenceAsync(string id, List<api.Controllers.EvidenceBase64Input> files, string? updatedBy = null, string? destructionMethod = null)
        {
            if (string.IsNullOrEmpty(id) || files == null || !files.Any()) return false;

            var allowedTypes = new[] { ".jpeg", ".jpg", ".png", ".pdf", ".doc", ".docx", ".xls", ".xlsx" };

            try
            {
                var destructionEntity = await _destructionCollection
                    .Find(ByIdOrRegistrationIdFilter(id))
                    .FirstOrDefaultAsync();

                if (destructionEntity == null) return false;

                string currentStatus = destructionEntity.ValidateStatus?.ToUpper().Trim() ?? "";
                if (currentStatus != "DS05" && currentStatus != "DS03" && currentStatus != "DS04" && currentStatus != "PENDING")
                {
                    return false;
                }

                string? oldStatus = destructionEntity.ValidateStatus;

                var regEntity = !string.IsNullOrEmpty(destructionEntity.RegistrationId)
                    ? _registrationRepo.GetById(destructionEntity.RegistrationId)
                    : null;

                // Pull destructionMethod directly from destruction record, with fallback to registration
                string resolvedDestructionMethod = !string.IsNullOrWhiteSpace(destructionEntity.DestructionMethod) && destructionEntity.DestructionMethod.Trim() != "-"
                    ? destructionEntity.DestructionMethod.Trim()
                    : "";

                if (string.IsNullOrEmpty(resolvedDestructionMethod))
                {
                    if (regEntity != null)
                    {
                        var methodHard = regEntity.destructionMethodHardCopy;
                        var methodElec = regEntity.destructionMethodElectronic;
                        if (!string.IsNullOrWhiteSpace(methodHard) && !string.IsNullOrWhiteSpace(methodElec))
                            resolvedDestructionMethod = $"{methodHard} / {methodElec}";
                        else if (!string.IsNullOrWhiteSpace(methodHard))
                            resolvedDestructionMethod = methodHard;
                        else if (!string.IsNullOrWhiteSpace(methodElec))
                            resolvedDestructionMethod = methodElec;
                        else
                            resolvedDestructionMethod = "-";
                    }
                    else
                    {
                        resolvedDestructionMethod = "-";
                    }
                }

                // Resolve updatedBy
                string resolvedUpdatedBy = !string.IsNullOrWhiteSpace(updatedBy)
                    ? updatedBy.Trim()
                    : (!string.IsNullOrWhiteSpace(destructionEntity.MakerName) ? destructionEntity.MakerName : "System");

                // Note: Keep current validateStatus (e.g. DS / DS / DS). Status will transition to DS when user clicks Submit.
                destructionEntity.DestructionMethod = resolvedDestructionMethod;
                destructionEntity.UpdatedAt = DateTime.UtcNow;
                await _destructionCollection.ReplaceOneAsync(x => x.Id == destructionEntity.Id, destructionEntity);

                if (regEntity != null)
                {
                    regEntity.updatedAt = DateTime.UtcNow;
                    _registrationRepo.Update(regEntity);
                }

                var evidenceList = new List<DestructionEvidence>();
                var fileNames = new List<string>();

                foreach (var file in files)
                {
                    var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                    if (!allowedTypes.Contains(ext))
                    {
                        _logger.LogWarning($"[UploadDestructionEvidence] ข้ามไฟล์ {file.FileName} เนื่องจากประเภทไม่ได้รับอนุญาต");
                        continue;
                    }

                    string cleanBase64 = file.Base64String;
                    if (cleanBase64.Contains(","))
                    {
                        cleanBase64 = cleanBase64.Substring(cleanBase64.IndexOf(",") + 1);
                    }
                    byte[] fileBytes = Convert.FromBase64String(cleanBase64);

                    evidenceList.Add(new DestructionEvidence
                    {
                        DestructionId = destructionEntity.Id,
                        FileName = Path.GetFileName(file.FileName),
                        FileData = fileBytes, // เซฟลง DB เป็น Binary
                        MimeType = file.ContentType,
                        FileSize = fileBytes.Length,
                        UploadedBy = resolvedUpdatedBy,
                        CreatedAt = DateTime.UtcNow
                    });

                    fileNames.Add(file.FileName);
                }

                if (evidenceList.Any())
                {
                    await _destructionRepo.DeleteEvidenceByDestructionIdAsync(destructionEntity.Id!);
                    await _destructionRepo.InsertManyEvidenceAsync(evidenceList);
                }

                string filesSummary = string.Join(", ", fileNames);
                string uploadDept = regEntity?.departMent ?? "-";

                await _auditLogService.LogActivityAsync(
                    destructionEntity.MakerCode ?? destructionEntity.Id!,
                    oldStatus ?? "",
                    oldStatus ?? "",
                    resolvedUpdatedBy,
                    "Upload Destruction Evidence",
                    "Destruction",
                    "Success",
                    $"Maker ({resolvedUpdatedBy}) แนบหลักฐานการทำลาย {evidenceList.Count} ไฟล์: {filesSummary}",
                    department: uploadDept
                );

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[UploadDestructionEvidence Fatal Error]: {ex.ToString()}");
                return false;
            }
        }

        public async Task<List<DestructionEvidence>> GetEvidenceListByDestructionIdAsync(string destructionId)
        {
            if (string.IsNullOrEmpty(destructionId)) return new List<DestructionEvidence>();

            // หา entity ก่อน (รองรับทั้ง ObjectId และ registration id)
            var entity = await _destructionCollection
                .Find(ByIdOrRegistrationIdFilter(destructionId))
                .FirstOrDefaultAsync();

            if (entity == null) return new List<DestructionEvidence>();

            // query evidence ด้วย entity.Id (ObjectId) ที่ใช้ตอน upload
            return await _destructionRepo.GetEvidenceListByDestructionIdAsync(entity.Id!);
        }

        public async Task<bool> CheckerApproveDestruction(string id, string? approverName)
        {
            if (string.IsNullOrEmpty(id)) return false;

            var entity = await _destructionCollection.Find(ByIdOrRegistrationIdFilter(id)).FirstOrDefaultAsync();
            if (entity == null || !IsValidTransition(entity.ValidateStatus, "DS02")) return false;

            string oldStatus = entity.ValidateStatus!;
            entity.ValidateStatus = "DS02";
            entity.UpdatedAt = DateTime.UtcNow;

            await _destructionCollection.ReplaceOneAsync(x => x.Id == entity.Id, entity);

            string ckDept = "-";
            string ckMakerCode = entity.MakerCode ?? id;
            if (!string.IsNullOrEmpty(entity.RegistrationId))
            {
                var regEntity = _registrationRepo.GetById(entity.RegistrationId);
                if (regEntity != null)
                {
                    ckDept = regEntity.departMent ?? "-";
                    ckMakerCode = regEntity.makerCode ?? ckMakerCode;
                    regEntity.validateStatus = "DS02";
                    regEntity.updatedAt = DateTime.UtcNow;
                    _registrationRepo.Update(regEntity);
                }
            }

            await _auditLogService.LogActivityAsync(
                ckMakerCode,
                oldStatus,
                entity.ValidateStatus,
                approverName!,
                "Destruction Approved by Checker",
                "Destruction",
                "Success",
                "Checker ตรวจสอบหลักฐานผ่าน ส่งต่อให้ BU Head พิจารณาอนุมัติทำลาย",
                department: ckDept
            );

            return true;
        }

        public async Task<bool> BuHeadApproveDestruction(string id, string? approverName)
        {
            if (string.IsNullOrEmpty(id)) return false;

            var entity = await _destructionCollection.Find(ByIdOrRegistrationIdFilter(id)).FirstOrDefaultAsync();
            if (entity == null || !IsValidTransition(entity.ValidateStatus, "DESTROYED")) return false;

            string oldStatus = entity.ValidateStatus!;
            string buDept = "-";
            string buMakerCode = entity.MakerCode ?? id;

            // Validate Data User role BEFORE updating status
            if (!string.IsNullOrEmpty(entity.RegistrationId))
            {
                var regEntity = _registrationRepo.GetById(entity.RegistrationId);
                if (regEntity != null)
                {
                    if (string.Equals(regEntity.dataRole, "Data User", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException("สิทธิ์ประเภท Data User ไม่ได้รับอนุญาตให้ดำเนินการจัดระบบส่งทำลายข้อมูลต้นฉบับได้");
                    }
                }
            }

            // Now update status
            entity.ValidateStatus = "DESTROYED";
            entity.UpdatedAt = DateTime.UtcNow;
            var destFilter = ObjectId.TryParse(entity.Id, out var destOid)
                ? Builders<DataDestruction>.Filter.Eq("_id", destOid)
                : Builders<DataDestruction>.Filter.Eq("_id", entity.Id);
            await _destructionCollection.ReplaceOneAsync(destFilter, entity);

            if (!string.IsNullOrEmpty(entity.RegistrationId))
            {
                var regEntity = _registrationRepo.GetById(entity.RegistrationId);
                if (regEntity != null)
                {
                    buDept = regEntity.departMent ?? "-";
                    buMakerCode = regEntity.makerCode ?? buMakerCode;

                    if (!string.IsNullOrEmpty(regEntity.storageLocationElectronic))
                    {
                        try
                        {
                            string originalFilePath = regEntity.storageLocationElectronic;
                            if (File.Exists(originalFilePath))
                            {
                                string trashFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "uploads", "trash", DateTime.UtcNow.Year.ToString());
                                if (!Directory.Exists(trashFolder)) Directory.CreateDirectory(trashFolder);

                                string trashFilePath = Path.Combine(trashFolder, Path.GetFileName(originalFilePath));
                                File.Move(originalFilePath, trashFilePath, overwrite: true);
                            }
                        }
                        catch (Exception exFile)
                        {
                            _logger.LogError(exFile, $"[File Process Error]: {exFile.Message}");
                        }
                    }

                    regEntity.validateStatus = "DESTROYED";
                    regEntity.updatedAt = DateTime.UtcNow;
                    _registrationRepo.Update(regEntity);
                }
            }

            if (_deletedDestructionCollection != null)
            {
                try
                {
                    var regSnapshot = !string.IsNullOrEmpty(entity.RegistrationId)
                        ? _registrationRepo.GetById(entity.RegistrationId)?.ToBsonDocument()
                        : null;

                    var snapshotLog = new BsonDocument
                    {
                        { "destructionId", entity.Id },
                        { "registrationId", entity.RegistrationId },
                        { "makerCode", buMakerCode },
                        { "dataName", entity.DocumentName },
                        { "action", "DESTROYED" },
                        { "approvedByBUHead", approverName ?? "System User" },
                        { "destroyedAt", DateTime.UtcNow },
                        { "fullDestructionData", entity.ToBsonDocument() },
                        { "fullSnapshotData", regSnapshot ?? new BsonDocument() }
                    };

                    await _deletedDestructionCollection.InsertOneAsync(snapshotLog);
                }
                catch (Exception exMongo)
                {
                    _logger.LogError(exMongo, $"[Mongo Snapshot Log Error]: {exMongo.Message}");
                }
            }

            await _auditLogService.LogActivityAsync(
                buMakerCode, oldStatus, "DESTROYED",
                approverName!, "BU Head Approve Destruction", "Destruction", "Success",
                $"BU Head ({approverName!}) อนุมัติทำลายเอกสารรหัส {buMakerCode} เรียบร้อยแล้ว (สถานะ DESTROYED)",
                department: buDept
            );

            return true;
        }

        public async Task<bool> ReturnDestruction(string id, string? approverName, string role, string? remark)
        {
            if (string.IsNullOrEmpty(id)) return false;

            var entity = await _destructionCollection.Find(ByIdOrRegistrationIdFilter(id)).FirstOrDefaultAsync();
            if (entity == null) return false;

            string oldStatus = entity.ValidateStatus ?? "";
            string targetStatus = "";

            if (role.Trim().ToLower() == "checker")
            {
                targetStatus = "DS03";
            }
            else if (role.Trim().ToLower() == "buhead" || role.Trim().ToLower() == "bu head")
            {
                targetStatus = "DS04";
            }
            else
            {
                targetStatus = "DS03";
            }

            if (!IsValidTransition(oldStatus, targetStatus)) return false;

            entity.ValidateStatus = targetStatus;
            entity.UpdatedAt = DateTime.UtcNow;
            entity.Remark = $"{remark} | Returned by {role}: {approverName!}";
            await _destructionRepo.UpdateDestructionAsync(entity);

            string returnDept = "-";
            string returnMakerCode = entity.MakerCode ?? id;
            if (!string.IsNullOrEmpty(entity.RegistrationId))
            {
                var regEntity = _registrationRepo.GetById(entity.RegistrationId);
                if (regEntity != null)
                {
                    returnDept = regEntity.departMent ?? "-";
                    returnMakerCode = regEntity.makerCode ?? returnMakerCode;
                    regEntity.validateStatus = targetStatus;
                    regEntity.updatedAt = DateTime.UtcNow;
                    regEntity.remark = remark ?? "-";
                    _registrationRepo.Update(regEntity);
                }
            }

            string roleLabel = string.Equals(role, "checker", StringComparison.OrdinalIgnoreCase) ? "Checker" : "BU Head";
            string logRemark = string.IsNullOrEmpty(remark) ? $"{roleLabel} ส่งคำขอทำลายรหัส {returnMakerCode} กลับไปให้ Maker แก้ไข" : $"{remark} (รหัส: {returnMakerCode})";

            await _auditLogService.LogActivityAsync(
                returnMakerCode,
                oldStatus,
                targetStatus,
                approverName!,
                $"{roleLabel} Return Destruction",
                "Destruction",
                "Returned",
                logRemark,
                department: returnDept
            );

            return true;
        }

        public async Task<bool> RejectDestruction(string id, string? approverName, string role, string? remark)
        {
            if (string.IsNullOrEmpty(id)) return false;

            var entity = await _destructionCollection.Find(ByIdOrRegistrationIdFilter(id)).FirstOrDefaultAsync();
            if (entity == null) return false;

            string oldStatus = entity.ValidateStatus ?? "";
            string targetStatus = "REJECTED";

            // Validate transition before updating
            if (!IsValidTransition(oldStatus, targetStatus)) return false;

            entity.ValidateStatus = targetStatus;
            entity.UpdatedAt = DateTime.UtcNow;
            string reason = string.IsNullOrEmpty(remark) ? "ไม่ได้ระบุเหตุผล" : remark;
            entity.Remark = $"{reason} | Rejected by {role}: {approverName!}";

            await _destructionRepo.UpdateDestructionAsync(entity);

            string rejectDept = "-";
            string rejectMakerCode = entity.MakerCode ?? id;
            if (!string.IsNullOrEmpty(entity.RegistrationId))
            {
                var regEntity = _registrationRepo.GetById(entity.RegistrationId);
                if (regEntity != null)
                {
                    rejectDept = regEntity.departMent ?? "-";
                    rejectMakerCode = regEntity.makerCode ?? rejectMakerCode;
                    regEntity.validateStatus = targetStatus;
                    regEntity.updatedAt = DateTime.UtcNow;
                    regEntity.remark = reason;
                    _registrationRepo.Update(regEntity);
                }
            }

            string roleLabel = string.Equals(role, "checker", StringComparison.OrdinalIgnoreCase) ? "Checker" : "BU Head";
            string logRemark = string.IsNullOrEmpty(remark) ? $"{roleLabel} ปฏิเสธคำขอทำลายรหัส {rejectMakerCode}" : $"{reason} (รหัส: {rejectMakerCode})";

            await _auditLogService.LogActivityAsync(
                rejectMakerCode,
                oldStatus,
                targetStatus,
                approverName!,
                $"{role} Reject Destruction",
                "Destruction",
                "Rejected",
                reason,
                department: rejectDept
            );

            return true;
        }

        public async Task<DataDestruction?> GetDestructionScheduleByIdAsync(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id)) return null;

                var record = await _destructionCollection
                    .Find(ByIdOrRegistrationIdFilter(id))
                    .FirstOrDefaultAsync();

                return record;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[GetDestructionScheduleByIdAsync Error]: {ex.Message}");
                return null;
            }
        }

        public object GetDestructionSchedule(QueryParameters queryParams)
        {
            var builder = Builders<DataDestruction>.Filter;
            var filter = builder.Empty;

            if (!string.IsNullOrWhiteSpace(queryParams.status))
            {
                filter &= builder.Or(
                    builder.Regex(x => x.ValidateStatus, new BsonRegularExpression(queryParams.status.Trim(), "i")),
                    builder.Regex(x => x.Status, new BsonRegularExpression(queryParams.status.Trim(), "i"))
                );
            }
            else
            {
                var allowedStatuses = new[] {
                    "Expired", "Overdue", "Pending", "PENDING",
                    "DS05", "DS01", "DS02", "DS03", "DS04", "REJECTED"
                };

                filter &= builder.Or(
                    builder.In(x => x.ValidateStatus, allowedStatuses),
                    builder.In(x => x.Status, allowedStatuses)
                );
            }

            if (!string.IsNullOrEmpty(queryParams.departMent))
            {
                var escapedDept = System.Text.RegularExpressions.Regex.Escape(queryParams.departMent.Trim());
                filter &= builder.Regex(x => x.Department, new BsonRegularExpression($"^{escapedDept}($|L\\d|_|-|\\s|/)", "i"));
            }

            if (!string.IsNullOrEmpty(queryParams.makerCode))
            {
                filter &= builder.Regex(x => x.MakerCode, new BsonRegularExpression(queryParams.makerCode.Trim(), "i"));
            }

            if (!string.IsNullOrEmpty(queryParams.documentName))
            {
                filter &= builder.Regex(x => x.DocumentName, new BsonRegularExpression(queryParams.documentName.Trim(), "i"));
            }

            if (!string.IsNullOrEmpty(queryParams.isExecuted))
            {
                filter &= builder.Regex(x => x.IsExecuted, new BsonRegularExpression(queryParams.isExecuted.Trim(), "i"));
            }

            if (queryParams.year is > 0)
            {
                int ceYear = queryParams.year.Value > 2500 ? queryParams.year.Value - 543 : queryParams.year.Value;
                int beYear = ceYear + 543;
                filter &= builder.Or(
                    builder.Eq(x => x.Year, ceYear),
                    builder.Eq(x => x.Year, beYear)
                );
            }

            if (queryParams.dateFrom.HasValue)
            {
                filter &= builder.Gte(x => x.CreatedAt, queryParams.dateFrom.Value.Date);
            }

            if (queryParams.dateTo.HasValue)
            {
                filter &= builder.Lte(x => x.CreatedAt, queryParams.dateTo.Value.Date.AddDays(1).AddTicks(-1));
            }

            if (!string.IsNullOrWhiteSpace(queryParams.keyword))
            {
                var kwRegex = new BsonRegularExpression(queryParams.keyword.Trim(), "i");
                filter &= builder.Or(
                    builder.Regex(x => x.DocumentName, kwRegex),
                    builder.Regex(x => x.MakerCode, kwRegex),
                    builder.Regex(x => x.RopaId, kwRegex),
                    builder.Regex(x => x.Department, kwRegex),
                    builder.Regex(x => x.MakerName, kwRegex)
                );
            }

            var query = _destructionCollection.Find(filter).SortByDescending(x => x.UpdatedAt);
            List<DataDestruction> requests;

            if (queryParams.pageSize.HasValue && queryParams.pageSize.Value > 0)
            {
                int limit = queryParams.pageSize.Value;
                int pageNumber = queryParams.pageNumber.HasValue && queryParams.pageNumber.Value > 0 ? queryParams.pageNumber.Value : 1;
                int skip = (pageNumber - 1) * limit;
                requests = query.Skip(skip).Limit(limit).ToList();
            }
            else
            {
                requests = query.ToList();
            }

            return requests;
        }

        public List<DataRegistration> GetPendingBuHeadApprovals()
        {
            var filter = Builders<DataRegistration>.Filter.Eq(x => x.validateStatus, "DS02");
            return _registrationCollection.Find(filter).ToList();
        }

        public object GetViewInboxDestruction(string? checkCode, string? buHeadCode, string? role)
        {
            var builder = Builders<DataDestruction>.Filter;
            var filter = builder.Empty;

            if (!string.IsNullOrEmpty(role))
            {
                string targetRole = role.Trim().ToLower();
                if (targetRole == "checker")
                    filter &= builder.Eq(x => x.ValidateStatus, "DS01");
                else if (targetRole == "buhead" || targetRole == "bu")
                    filter &= builder.Eq(x => x.ValidateStatus, "DS02");
            }
            else
            {
                filter &= builder.In(x => x.ValidateStatus, new[] { "DS01", "DS02" });
            }

            var results = _destructionCollection.Find(filter)
                .SortByDescending(x => x.UpdatedAt)
                .ToList();

            var formattedList = results.Select(x => new
            {
                id = x.Id ?? "",
                makerName = x.MakerName,
                department = x.Department,
                ropaId = "-",
                makerCode = x.MakerCode,
                documentName = x.DocumentName,
                validateStatus = x.ValidateStatus,
                updatedAt = x.UpdatedAt
            }).ToList();

            return formattedList;
        }

        public List<DashboardObject> GetDestructionDashboard(string? filterStr)
        {
            var result = new List<DashboardObject>();
            try
            {
                var builder = Builders<DataDestruction>.Filter;
                var baseFilter = builder.Empty;

                if (!string.IsNullOrEmpty(filterStr))
                {
                    string search = filterStr.Trim();
                    baseFilter &= builder.Or(
                        builder.Eq(x => x.MakerName, search),
                        builder.Eq(x => x.Department, search),
                        builder.Eq(x => x.MakerCode, search)
                    );
                }

                var waitingEvidenceFilter = baseFilter & (
                    builder.Eq(x => x.ValidateStatus, "DS05") |
                    builder.Eq(x => x.ValidateStatus, "Pending") |
                    builder.Eq(x => x.ValidateStatus, "DS03") |
                    builder.Eq(x => x.ValidateStatus, "DS04")
                );
                var pendingCheckerFilter = baseFilter & builder.Eq(x => x.ValidateStatus, "DS01");
                var pendingBuFilter = baseFilter & builder.Eq(x => x.ValidateStatus, "DS02");
                var destroyedFilter = baseFilter & builder.Eq(x => x.ValidateStatus, "DESTROYED");
                var returnedFilter = baseFilter & builder.In(x => x.ValidateStatus, new[] { "DS03", "DS04" });

                var waitingEvidenceCount = _destructionCollection.CountDocuments(waitingEvidenceFilter);
                var pendingCheckerCount = _destructionCollection.CountDocuments(pendingCheckerFilter);
                var pendingBuCount = _destructionCollection.CountDocuments(pendingBuFilter);
                var destroyedCount = _destructionCollection.CountDocuments(destroyedFilter);
                var returnedCount = _destructionCollection.CountDocuments(returnedFilter);

                result.Add(new DashboardObject { Status = "Waiting for Evidence", Count = (int)waitingEvidenceCount });
                result.Add(new DashboardObject { Status = "Pending Checker Review", Count = (int)pendingCheckerCount });
                result.Add(new DashboardObject { Status = "Pending BU Review", Count = (int)pendingBuCount });
                result.Add(new DashboardObject { Status = "Destroyed", Count = (int)destroyedCount });
                result.Add(new DashboardObject { Status = "Returned", Count = (int)returnedCount });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[GetDestructionDashboard Error]: {ex.Message}");
            }
            return result;
        }
        public async Task<List<object>> GetDestructionHistoryAsync(string documentId)
        {
            if (string.IsNullOrEmpty(documentId)) return new List<object>();

            try
            {
                var entity = await _destructionCollection.Find(ByIdOrRegistrationIdFilter(documentId)).FirstOrDefaultAsync();

                string destructionId = entity?.Id ?? documentId;
                string registrationId = entity?.RegistrationId ?? "";
                string destructionMakerCode = entity?.MakerCode ?? "";
                string ropaId = entity?.RopaId ?? "";

                string regMakerCode = "";
                if (!string.IsNullOrEmpty(registrationId))
                {
                    var regEntity = _registrationRepo.GetById(registrationId);
                    regMakerCode = regEntity?.makerCode ?? "";
                    if (string.IsNullOrEmpty(ropaId))
                        ropaId = regEntity?.ropaId ?? "";
                }

                var builder = Builders<BsonDocument>.Filter;
                var orFilters = new List<FilterDefinition<BsonDocument>>();

                if (!string.IsNullOrEmpty(destructionId))
                {
                    orFilters.Add(builder.Eq("assetId", destructionId));
                    orFilters.Add(builder.Eq("AssetId", destructionId));
                }

                if (!string.IsNullOrEmpty(registrationId))
                {
                    orFilters.Add(builder.Eq("assetId", registrationId));
                    orFilters.Add(builder.Eq("AssetId", registrationId));
                }

                if (!string.IsNullOrEmpty(destructionMakerCode))
                {
                    orFilters.Add(builder.Eq("assetId", destructionMakerCode));
                    orFilters.Add(builder.Eq("AssetId", destructionMakerCode));
                    orFilters.Add(builder.Regex("remark", new BsonRegularExpression(destructionMakerCode, "i")));
                    orFilters.Add(builder.Regex("Remark", new BsonRegularExpression(destructionMakerCode, "i")));
                }

                if (!string.IsNullOrEmpty(regMakerCode) && regMakerCode != destructionMakerCode)
                {
                    orFilters.Add(builder.Eq("assetId", regMakerCode));
                    orFilters.Add(builder.Eq("AssetId", regMakerCode));
                    orFilters.Add(builder.Regex("remark", new BsonRegularExpression(regMakerCode, "i")));
                    orFilters.Add(builder.Regex("Remark", new BsonRegularExpression(regMakerCode, "i")));
                }

                // -digit sequence format matching (e.g. IT- for IT--)
                foreach (var code in new[] { destructionMakerCode, regMakerCode })
                {
                    if (!string.IsNullOrEmpty(code))
                    {
                        var parts = code.Split('-');
                        if (parts.Length >= 3 && int.TryParse(parts[^1], out int seq))
                        {
                            string fourDigitSeq = $"{parts[0].ToUpperInvariant()}-{seq:D4}";
                            orFilters.Add(builder.Eq("assetId", fourDigitSeq));
                            orFilters.Add(builder.Eq("AssetId", fourDigitSeq));
                        }
                    }
                }

                if (!string.IsNullOrEmpty(destructionId))
                {
                    orFilters.Add(builder.Regex("remark", new BsonRegularExpression(destructionId, "i")));
                    orFilters.Add(builder.Regex("Remark", new BsonRegularExpression(destructionId, "i")));
                }

                if (!string.IsNullOrEmpty(registrationId))
                {
                    orFilters.Add(builder.Regex("remark", new BsonRegularExpression(registrationId, "i")));
                    orFilters.Add(builder.Regex("Remark", new BsonRegularExpression(registrationId, "i")));
                }

                if (!string.IsNullOrEmpty(ropaId))
                {
                    orFilters.Add(builder.Eq("assetId", ropaId));
                    orFilters.Add(builder.Eq("AssetId", ropaId));
                }

                var filter = orFilters.Count > 0 ? builder.Or(orFilters) : builder.Empty;
                var sort = Builders<BsonDocument>.Sort.Ascending("timestamp").Ascending("Timestamp").Ascending("date");

                var logs = await _activityLogCollection.Find(filter).Sort(sort).ToListAsync();

                var historyList = new List<object>();
                foreach (var log in logs)
                {
                    string logUser = log.Contains("user") && !log["user"].IsBsonNull ? log["user"].AsString
                                   : (log.Contains("User") && !log["User"].IsBsonNull ? log["User"].AsString : "System");

                    string logActivity = log.Contains("activity") && !log["activity"].IsBsonNull ? log["activity"].AsString
                                       : (log.Contains("Activity") && !log["Activity"].IsBsonNull ? log["Activity"].AsString : "-");

                    string logOldValue = log.Contains("oldValue") && !log["oldValue"].IsBsonNull ? log["oldValue"].AsString
                                       : (log.Contains("OldValue") && !log["OldValue"].IsBsonNull ? log["OldValue"].AsString : "-");

                    string logNewValue = log.Contains("newValue") && !log["newValue"].IsBsonNull ? log["newValue"].AsString
                                       : (log.Contains("NewValue") && !log["NewValue"].IsBsonNull ? log["NewValue"].AsString : "-");

                    string logResult = log.Contains("result") && !log["result"].IsBsonNull ? log["result"].AsString
                                     : (log.Contains("Result") && !log["Result"].IsBsonNull ? log["Result"].AsString : "Success");

                    string logPage = log.Contains("pageFunction") && !log["pageFunction"].IsBsonNull ? log["pageFunction"].AsString
                                   : (log.Contains("PageFunction") && !log["PageFunction"].IsBsonNull ? log["PageFunction"].AsString : "Destruction");

                    string logDept = log.Contains("department") && !log["department"].IsBsonNull ? log["department"].AsString
                                   : (log.Contains("Department") && !log["Department"].IsBsonNull ? log["Department"].AsString : "-");

                    string logRemark = log.Contains("remark") && !log["remark"].IsBsonNull ? log["remark"].AsString
                                     : (log.Contains("Remark") && !log["Remark"].IsBsonNull ? log["Remark"].AsString : "-");

                    DateTime logTimestamp = log.Contains("timestamp") && !log["timestamp"].IsBsonNull ? log["timestamp"].ToUniversalTime()
                                          : (log.Contains("Timestamp") && !log["Timestamp"].IsBsonNull ? log["Timestamp"].ToUniversalTime()
                                          : (log.Contains("date") && !log["date"].IsBsonNull ? log["date"].ToUniversalTime() : DateTime.UtcNow));

                    historyList.Add(new
                    {
                        user = logUser,
                        actionBy = logUser,
                        activity = logActivity,
                        action = logActivity,
                        oldValue = logOldValue,
                        newValue = logNewValue,
                        result = logResult,
                        pageFunction = logPage,
                        department = logDept,
                        remark = logRemark,
                        timestamp = logTimestamp
                    });
                }

                return historyList;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[GetDestructionHistory Error]: {ex.Message}");
                return new List<object>();
            }
        }
    }
}