using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Interfaces;
using api.Models.datadestruction;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Driver;

namespace api.Repositories
{
    public class DestructionRepository : IDestructionRepository
    {
        private readonly IMongoCollection<DestructionEvidence> _evidenceCollection;
        private readonly IMongoCollection<DataDestruction> _destructionCollection;

        public DestructionRepository(IMongoDatabase database)
        {
            _destructionCollection = database.GetCollection<DataDestruction>("destructions");
            _evidenceCollection = database.GetCollection<DestructionEvidence>("evidences");
        }

        public async Task<DestructionEvidence?> GetEvidenceByDestructionIdAsync(string destructionId)
        {
            // ตรวจสอบและค้นหาโดยตรง (หากในอนาคตค่า destructionId ถูกเก็บเป็นสตริงธรรมดาก็จะค้นหาเจอ)
            var evidence = await _evidenceCollection.Find(x => x.DestructionId == destructionId).FirstOrDefaultAsync();

            // หากไม่เจอด้วย DestructionId ลองตรวจสอบว่าค่า id ที่ส่งมาเป็น ObjectId ของตัวฟิลด์ _id เองหรือไม่
            if (evidence == null && ObjectId.TryParse(destructionId, out ObjectId objectId))
            {
                // ค้นหาจากฟิลด์ Id หลักของเอกสารแทนในกรณีที่หน้าบ้านส่งค่า _id มาในช่องนี้
                evidence = await _evidenceCollection.Find(x => x.Id == destructionId).FirstOrDefaultAsync();
            }

            return evidence;
        }

        public async Task InsertEvidenceAsync(DestructionEvidence evidence)
        {
            await _evidenceCollection.InsertOneAsync(evidence);
        }

        public async Task InsertManyEvidenceAsync(List<DestructionEvidence> evidences)
        {
            if (evidences == null || !evidences.Any()) return;
            await _evidenceCollection.InsertManyAsync(evidences);
        }

        public async Task<List<DestructionEvidence>> GetEvidenceListByDestructionIdAsync(string destructionId)
        {
            return await _evidenceCollection
                .Find(x => x.DestructionId == destructionId)
                .SortByDescending(x => x.CreatedAt)
                .ToListAsync();
        }

        public async Task DeleteEvidenceByDestructionIdAsync(string destructionId)
        {
            await _evidenceCollection.DeleteManyAsync(x => x.DestructionId == destructionId);
        }

        public async Task<bool> UpdateEvidenceAsync(DestructionEvidence evidence)
        {
            var result = await _evidenceCollection.ReplaceOneAsync(x => x.Id == evidence.Id, evidence);
            return result.IsAcknowledged && result.ModifiedCount > 0;
        }

        public async Task InsertDestructionAsync(DataDestruction destruction)
        {
            await _destructionCollection.InsertOneAsync(destruction);
        }

        public async Task<DataDestruction?> GetDestructionByIdAsync(string id)
        {
            if (ObjectId.TryParse(id, out ObjectId objectId))
            {
                var filter = Builders<DataDestruction>.Filter.Eq("_id", objectId);
                return await _destructionCollection.Find(filter).FirstOrDefaultAsync();
            }

            return null;
        }

        public async Task<DataDestruction?> GetDestructionByRegistrationIdAsync(string registrationId)
        {
            var entity = await _destructionCollection.Find(x => x.RegistrationId == registrationId).FirstOrDefaultAsync();

            if (entity == null && ObjectId.TryParse(registrationId, out ObjectId objectId))
            {
                entity = await _destructionCollection.Find(x => x.Id == registrationId).FirstOrDefaultAsync();
            }

            return entity;
        }

        public async Task<bool> UpdateDestructionAsync(DataDestruction destruction)
        {
            destruction.UpdatedAt = DateTime.UtcNow;
            var result = await _destructionCollection.ReplaceOneAsync(x => x.Id == destruction.Id, destruction);
            return result.IsAcknowledged && result.ModifiedCount > 0;
        }

        public IQueryable<DataDestruction> GetQueryable()
        {
            return _destructionCollection.AsQueryable();
        }

        public List<DataDestruction> GetPendingDestructionsByStatus(string status)
        {
            return _destructionCollection.Find(x => x.ValidateStatus == status).ToList();
        }

        public List<DataDestruction> GetInboxDestructions(string? checkCode, string? buHeadCode, string? role)
        {
            var filterBuilder = Builders<DataDestruction>.Filter;
            var filter = filterBuilder.Empty;

            if (!string.IsNullOrEmpty(role))
            {
                string targetRole = role.Trim().ToLower();
                if (targetRole == "checker")
                {
                    filter = filterBuilder.And(
                        filterBuilder.Eq(x => x.ValidateStatus, "DS01"),
                        !string.IsNullOrEmpty(checkCode) ? filterBuilder.Eq(x => x.CheckerName, checkCode) : filterBuilder.Empty
                    );
                }
                else if (targetRole == "buhead" || targetRole == "bu")
                {
                    filter = filterBuilder.And(
                        filterBuilder.Eq(x => x.ValidateStatus, "DS02"),
                        !string.IsNullOrEmpty(buHeadCode) ? filterBuilder.Eq(x => x.BuHeadName, buHeadCode) : filterBuilder.Empty
                    );
                }
            }
            else
            {
                filter = filterBuilder.Or(
                    filterBuilder.Eq(x => x.ValidateStatus, "DS01"),
                    filterBuilder.Eq(x => x.ValidateStatus, "DS02")
                );
            }

            return _destructionCollection.Find(filter)
                                         .Sort(Builders<DataDestruction>.Sort.Descending(x => x.UpdatedAt))
                                         .ToList();
        }

        public async Task<List<DataDestruction>> GetDestructionsByFilterAsync(string? department, string? makerCode, string? documentName, List<string>? statuses)
        {
            var filterBuilder = Builders<DataDestruction>.Filter;
            var filter = filterBuilder.Empty;

            if (!string.IsNullOrEmpty(department))
                filter = filterBuilder.And(filter, filterBuilder.Regex(x => x.Department, new BsonRegularExpression(department, "i")));

            if (!string.IsNullOrEmpty(makerCode))
                filter = filterBuilder.And(filter, filterBuilder.Regex(x => x.MakerCode, new BsonRegularExpression(makerCode, "i")));

            if (!string.IsNullOrEmpty(documentName))
                filter = filterBuilder.And(filter, filterBuilder.Regex(x => x.DocumentName, new BsonRegularExpression(documentName, "i")));

            if (statuses != null && statuses.Count > 0)
                filter = filterBuilder.And(filter, filterBuilder.In(x => x.ValidateStatus, statuses));

            return await _destructionCollection.Find(filter)
                                               .Sort(Builders<DataDestruction>.Sort.Descending(x => x.UpdatedAt))
                                               .ToListAsync();
        }

        public async Task<long> CountDestructionsByStatusAsync(string status, string? searchFilter)
        {
            var filterBuilder = Builders<DataDestruction>.Filter;
            var filter = filterBuilder.Eq(x => x.ValidateStatus, status);

            if (!string.IsNullOrEmpty(searchFilter))
            {
                var searchRegex = new BsonRegularExpression(searchFilter, "i");
                var searchFilterQuery = filterBuilder.Or(
                    filterBuilder.Regex(x => x.MakerName, searchRegex),
                    filterBuilder.Regex(x => x.Department, searchRegex),
                    filterBuilder.Regex(x => x.MakerCode, searchRegex)
                );
                filter = filterBuilder.And(filter, searchFilterQuery);
            }

            return await _destructionCollection.CountDocumentsAsync(filter);
        }
    }
}