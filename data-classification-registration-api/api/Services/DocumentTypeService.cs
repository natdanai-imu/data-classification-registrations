using api.Interfaces;
using api.Models;
using MongoDB.Driver;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace api.Services
{
    public class DocumentTypeService : IDocumentTypeService
    {
        private readonly IMongoCollection<DocumentType> _collection;
        private readonly IAuditLogService _auditLogService;
        private readonly ILogger<DocumentTypeService> _logger;

        public DocumentTypeService(IMongoDatabase database, IAuditLogService auditLogService, ILogger<DocumentTypeService> logger)
        {
            _collection = database.GetCollection<DocumentType>("documenttypes");
            _auditLogService = auditLogService;
            _logger = logger;
        }

        public List<DocumentType> GetAll(string? keyword = null, string? status = null, int? pageNumber = null, int? pageSize = null)
        {
            var builder = Builders<DocumentType>.Filter;
            var filter = builder.Empty;

            if (!string.IsNullOrWhiteSpace(status))
            {
                filter &= builder.Regex(x => x.Status, new BsonRegularExpression(status.Trim(), "i"));
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kwRegex = new BsonRegularExpression(keyword.Trim(), "i");
                filter &= builder.Or(
                    builder.Regex(x => x.DocumentTypeCode, kwRegex),
                    builder.Regex(x => x.DocumentTypeName, kwRegex)
                );
            }

            var findFluent = _collection.Find(filter).SortBy(x => x.DocumentTypeCode);

            if (pageSize.HasValue && pageSize.Value > 0)
            {
                int limit = pageSize.Value;
                int skip = pageNumber.HasValue && pageNumber.Value > 1 ? (pageNumber.Value - 1) * limit : 0;
                return findFluent.Skip(skip).Limit(limit).ToList();
            }

            return findFluent.ToList();
        }

        public DocumentType? GetById(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out _)) return null;
            return _collection.Find(x => x.Id == id).FirstOrDefault();
        }

        public async Task<DocumentType> Create(DocumentType documentType)
        {
            documentType.Id = null;
            documentType.CreatedAt = DateTime.UtcNow;
            documentType.Status = "Active";

            _collection.InsertOne(documentType);

            // บันทึก Log หลัง Insert สำเร็จ
            await _auditLogService.LogActivityAsync(
                assetId: !string.IsNullOrEmpty(documentType.DocumentTypeCode) ? documentType.DocumentTypeCode : (documentType.Id ?? "-"),
                oldValue: "-",
                newValue: $"{documentType.DocumentTypeCode} | {documentType.DocumentTypeName}",
                user: "System",
                activity: "Create DocumentType",
                pageFunction: "DocumentType",
                resultStatus: "Success",
                remark: $"สร้าง Document Type ใหม่: {documentType.DocumentTypeName} (Code: {documentType.DocumentTypeCode})",
                department: "SYSTEM"
            );

            return documentType;
        }

        public async Task<bool> Update(string id, DocumentType documentType)
        {
            if (string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out _)) return false;

            var existing = GetById(id);
            if (existing == null) return false;

            var filter = Builders<DocumentType>.Filter.Eq(x => x.Id, id);
            var update = Builders<DocumentType>.Update
                .Set(x => x.DocumentTypeCode, documentType.DocumentTypeCode ?? existing.DocumentTypeCode)
                .Set(x => x.DocumentTypeName, documentType.DocumentTypeName ?? existing.DocumentTypeName)
                .Set(x => x.ExpireDay, documentType.ExpireDay)
                .Set(x => x.Status, documentType.Status ?? existing.Status)
                .Set(x => x.UpdatedAt, DateTime.UtcNow);

            var result = _collection.UpdateOne(filter, update);

            if (result.MatchedCount > 0)
            {
                await _auditLogService.LogActivityAsync(
                    assetId: !string.IsNullOrEmpty(documentType.DocumentTypeCode) ? documentType.DocumentTypeCode : id,
                    oldValue: $"{existing.DocumentTypeCode} | {existing.DocumentTypeName}",
                    newValue: $"{documentType.DocumentTypeCode} | {documentType.DocumentTypeName}",
                    user: "System",
                    activity: "Update DocumentType",
                    pageFunction: "DocumentType",
                    resultStatus: "Success",
                    remark: $"แก้ไข Document Type ID: {id} | {existing.DocumentTypeName} → {documentType.DocumentTypeName}",
                    department: "SYSTEM"
                );
            }

            return result.MatchedCount > 0;
        }

        public async Task<bool> Delete(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out _)) return false;

            var existing = GetById(id);

            var result = _collection.DeleteOne(x => x.Id == id);

            if (result.DeletedCount > 0 && existing != null)
            {
                await _auditLogService.LogActivityAsync(
                    assetId: !string.IsNullOrEmpty(existing.DocumentTypeCode) ? existing.DocumentTypeCode : id,
                    oldValue: $"{existing.DocumentTypeCode} | {existing.DocumentTypeName}",
                    newValue: "-",
                    user: "System",
                    activity: "Delete DocumentType",
                    pageFunction: "DocumentType",
                    resultStatus: "Success",
                    remark: $"ลบ Document Type: {existing.DocumentTypeName} (Code: {existing.DocumentTypeCode})",
                    department: "SYSTEM"
                );
            }

            return result.DeletedCount > 0;
        }
    }
}