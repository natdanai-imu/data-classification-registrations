using api.Interfaces;
using api.Models;
using MongoDB.Driver;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

namespace api.Repositories
{
    public class RegistrationRepository : IRegistrationRepository
    {
        private readonly IMongoDatabase _database;
        private readonly IMongoCollection<DataRegistration> _collection;
        private readonly IMongoCollection<SequenceCounter> _counters;
        private readonly ILogger<RegistrationRepository> _logger;

        public RegistrationRepository(IMongoDatabase database, ILogger<RegistrationRepository> logger)
        {
            _database = database;
            _logger = logger;
            _collection = database.GetCollection<DataRegistration>("registrations");
            _counters = database.GetCollection<SequenceCounter>("counters");
        }

        public List<DataRegistration> GetFilter(System.Linq.Expressions.Expression<Func<DataRegistration, bool>> filter, int limit = 1000)
        {
            return _collection.Find(filter).Limit(limit).ToList();
        }

        public IQueryable<DataRegistration> GetQueryable()
        {
            return _collection.AsQueryable();
        }

        public async Task InsertManyAsync(IEnumerable<DataRegistration> entities)
        {
            await _collection.InsertManyAsync(entities);
        }

        public async Task InsertAsync(DataRegistration entity)
        {
            await _collection.InsertOneAsync(entity);
        }

        public void Update(DataRegistration entity)
        {
            if (entity == null) return;

            if (!string.IsNullOrEmpty(entity.Id) && ObjectId.TryParse(entity.Id, out _))
            {
                var filter = Builders<DataRegistration>.Filter.Eq(x => x.Id, entity.Id);
                _collection.ReplaceOne(filter, entity);
            }
            else if (!string.IsNullOrEmpty(entity.ropaId))
            {
                var filter = Builders<DataRegistration>.Filter.Eq(x => x.ropaId, entity.ropaId);
                _collection.ReplaceOne(filter, entity);
            }
            else if (!string.IsNullOrEmpty(entity.makerCode))
            {
                var filter = Builders<DataRegistration>.Filter.Eq(x => x.makerCode, entity.makerCode);
                _collection.ReplaceOne(filter, entity);
            }
        }

        public DataRegistration? GetById(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;

            if (ObjectId.TryParse(id, out _))
            {
                var item = _collection.Find(x => x.Id == id).FirstOrDefault();
                if (item != null) return item;
            }

            return _collection.Find(x => x.ropaId == id || x.makerCode == id).FirstOrDefault();
        }

        public void Delete(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return;

            if (ObjectId.TryParse(id, out _))
            {
                _collection.DeleteOne(x => x.Id == id);
            }
            else
            {
                _collection.DeleteOne(x => x.ropaId == id || x.makerCode == id);
            }
        }

        public IQueryable<DataRegistration> GetAsQueryable()
        {
            return _collection.AsQueryable();
        }

        public IEnumerable<DataClassInfo> SearchRegistrations(QueryParameters queryParams)
        {

            var builder = Builders<DataRegistration>.Filter;
            var filterMongo = builder.Empty;

            if (queryParams.year.HasValue)
            {
                filterMongo &= builder.Eq(x => x.year, queryParams.year.Value);
            }

            if (!string.IsNullOrWhiteSpace(queryParams.departMent))
            {
                var escapedDept = System.Text.RegularExpressions.Regex.Escape(queryParams.departMent.Trim());
                filterMongo &= builder.Regex(x => x.departMent, new MongoDB.Bson.BsonRegularExpression($"^{escapedDept}($|L\\d|_|-|\\s|/)", "i"));
            }

            if (!string.IsNullOrWhiteSpace(queryParams.status))
            {
                filterMongo &= builder.Eq(x => x.validateStatus, queryParams.status.ToUpperInvariant().Trim());
            }

            if (!string.IsNullOrWhiteSpace(queryParams.makerCode))
            {
                filterMongo &= builder.Regex(x => x.makerCode, new MongoDB.Bson.BsonRegularExpression(queryParams.makerCode.Trim(), "i"));
            }

            if (!string.IsNullOrWhiteSpace(queryParams.documentName))
            {
                filterMongo &= builder.Regex(x => x.documentName, new MongoDB.Bson.BsonRegularExpression(queryParams.documentName.Trim(), "i"));
            }

            if (!string.IsNullOrWhiteSpace(queryParams.classificationLevel))
            {
                filterMongo &= builder.Regex(x => x.classificationLevel, new MongoDB.Bson.BsonRegularExpression(queryParams.classificationLevel.Trim(), "i"));
            }

            if (!string.IsNullOrWhiteSpace(queryParams.dataRole))
            {
                filterMongo &= builder.Regex(x => x.dataRole, new MongoDB.Bson.BsonRegularExpression(queryParams.dataRole.Trim(), "i"));
            }

            if (!string.IsNullOrWhiteSpace(queryParams.systemName))
            {
                filterMongo &= builder.AnyEq(x => x.storageSystemsCmdb, queryParams.systemName.Trim());
            }

            if (queryParams.dateFrom.HasValue)
            {
                filterMongo &= builder.Gte(x => x.createdAt, queryParams.dateFrom.Value.Date);
            }

            if (queryParams.dateTo.HasValue)
            {
                filterMongo &= builder.Lte(x => x.createdAt, queryParams.dateTo.Value.Date.AddDays(1).AddTicks(-1));
            }

            if (!string.IsNullOrWhiteSpace(queryParams.keyword))
            {
                var kwRegex = new MongoDB.Bson.BsonRegularExpression(queryParams.keyword.Trim(), "i");
                filterMongo &= builder.Or(
                    builder.Regex(x => x.documentName, kwRegex),
                    builder.Regex(x => x.makerCode, kwRegex),
                    builder.Regex(x => x.ropaId, kwRegex),
                    builder.Regex(x => x.departMent, kwRegex),
                    builder.Regex(x => x.makerName, kwRegex)
                );
            }

            var queryFind = _collection.Find(filterMongo).SortByDescending(x => x.createdAt);

            IFindFluent<DataRegistration, DataRegistration> queryPaged = queryFind;

            if (queryParams.pageSize.HasValue && queryParams.pageSize.Value > 0)
            {
                int pageSize = queryParams.pageSize.Value;
                int pageNumber = queryParams.pageNumber.HasValue && queryParams.pageNumber.Value > 0 ? queryParams.pageNumber.Value : 1;
                int skip = (pageNumber - 1) * pageSize;
                queryPaged = queryFind.Skip(skip).Limit(pageSize);
            }

            return queryPaged
                      .ToEnumerable()
                      .Select(x => new DataClassInfo
                      {
                          id = x.Id ?? string.Empty,
                          makerName = x.makerName,
                          department = x.departMent,
                          ropaId = x.ropaId,
                          makerCode = x.makerCode,
                          checkerName = x.checkerName,
                          buHeadName = x.buHeadName,
                          documentName = x.documentName,
                          documentType = x.documentType,
                          dataRole = x.dataRole,
                          validateStatus = x.validateStatus,
                          createdAt = x.createdAt,
                          updatedAt = x.updatedAt,
                          sequenceNumber = x.sequenceNumber,
                          year = x.year,
                          hasCopies = x.hasCopies,
                          dataDescription = x.dataDescription,
                          purpose = x.purPose,
                          classificationLevel = x.classificationLevel,
                          classificationReason = x.classificationReason,
                          associatedOwnerDept = x.associatedOwnerDept,
                          acquisitionMethod = x.acquisitionMethod,
                          sourceFrom = x.sourceFrom,

                          storageMethodHardCopy = x.storageMethodHardCopy,
                          storageMethodElectronic = x.storageMethodElectronic,
                          storageLocationHardCopy = x.storageLocationHardCopy,
                          storageLocationElectronic = x.storageLocationElectronic,
                          copyDetailHardCopy = x.copyDetailHardCopy,
                          copyDetailElectronic = x.copyDetailElectronic,
                          storageSystemsCmdb = x.storageSystemsCmdb ?? new List<string>(),

                          retentionPeriodHardCopy = x.retentionPeriodHardCopy,
                          retentionPeriodElectronic = x.retentionPeriodElectronic,

                          destrucdateHard = x.destrucdateHard,
                          destrucdateElec = x.destrucdateElec,

                          accessMeasureHardCopy = x.accessMeasureHardCopy,
                          accessMeasureElectronic = x.accessMeasureElectronic,
                          accessLimitHardCopy = x.accessLimitHardCopy,
                          accessLimitElectronic = x.accessLimitElectronic,

                          internalForwardHardCopy = x.internalForwardHardCopy,
                          internalForwardElectronic = x.internalForwardElectronic,
                          isDisclosedExternallyHardCopy = x.isDisclosedExternallyHardCopy,
                          isDisclosedExternallyElectronic = x.isDisclosedExternallyElectronic,
                          externalReceiverName = x.externalReceiverName,
                          disclosurePurpose = x.disclosurePurpose,
                          disclosureChannel = x.disclosureChannel,
                          disclosureEmailSender = x.disclosureEmailSender,
                          destructionMethodHardCopy = x.destructionMethodHardCopy,
                          destructionMethodElectronic = x.destructionMethodElectronic,
                          destructionPeriodHardMonths = x.destructionPeriodHardMonths,
                          destructionPeriodElecMonths = x.destructionPeriodElecMonths,
                          documentDate = x.documentDate
                      });
        }
        private string GetConfigValue(string key, string defaultValue)
        {
            var constantsCollection = _database.GetCollection<BsonDocument>("Constants");
            var doc = constantsCollection.Find(Builders<BsonDocument>.Filter.Eq("key", key)).FirstOrDefault();
            if (doc != null && doc.Contains("value"))
            {
                return doc["value"].ToString() ?? defaultValue;
            }
            return defaultValue;
        }

        public int GetNextSequence(string departmentCode, int year)
        {
            var counterId = $"seq_{departmentCode}_{year}";
            var filter = Builders<SequenceCounter>.Filter.Eq(c => c.Id, counterId);
            var update = Builders<SequenceCounter>.Update.Inc(c => c.CurrentValue, 1);

            var options = new FindOneAndUpdateOptions<SequenceCounter>
            {
                IsUpsert = true,
                ReturnDocument = ReturnDocument.After
            };

            var result = _counters.FindOneAndUpdate(filter, update, options);
            return result.CurrentValue;
        }

        public async Task BulkWriteRegistrationsAsync(List<InsertOneModel<DataRegistration>> models)
        {
            if (models == null || !models.Any()) return;
            var options = new BulkWriteOptions { IsOrdered = false };
            await _collection.BulkWriteAsync(models, options);
        }

        public async Task UpdateSequenceSync(Dictionary<(string Dept, int Year), int> sequenceCache)
        {
            if (sequenceCache == null || !sequenceCache.Any()) return;

            try
            {
                var models = new List<WriteModel<SequenceCounter>>();

                foreach (var kp in sequenceCache)
                {
                    var filter = Builders<SequenceCounter>.Filter.And(
                        Builders<SequenceCounter>.Filter.Eq("Department", kp.Key.Dept),
                        Builders<SequenceCounter>.Filter.Eq("Year", kp.Key.Year)
                    );

                    var update = Builders<SequenceCounter>.Update.Set("LastValue", kp.Value);
                    models.Add(new UpdateOneModel<SequenceCounter>(filter, update) { IsUpsert = true });
                }

                var options = new BulkWriteOptions { IsOrdered = false };
                await _counters.BulkWriteAsync(models, options);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[UpdateSequenceSync Bulk Error]");
                throw;
            }
        }

        public async Task<List<string>> GetClassificationLevelsAsync()
        {
            var collection = _database.GetCollection<BsonDocument>("form_dropdown_options");

            var config = await collection.Find(Builders<BsonDocument>.Filter.Eq("key", "Options_ClassificationLevel"))
                                         .FirstOrDefaultAsync();

            if (config != null && config.Contains("value"))
            {
                var valueArray = config["value"].AsBsonArray;
                var activeOptions = new List<string>();

                foreach (var item in valueArray)
                {
                    if (item.IsBsonDocument)
                    {
                        var obj = item.AsBsonDocument;
                        if (obj.Contains("isActive") && obj["isActive"].AsBoolean == true)
                        {
                            if (obj.Contains("label"))
                            {
                                activeOptions.Add(obj["label"].AsString);
                            }
                        }
                    }
                    else if (item.IsString)
                    {
                        activeOptions.Add(item.AsString);
                    }
                }
                return activeOptions;
            }

            return new List<string>();
        }

        public IEnumerable<DataClassInfo> GetDestructionListByMaker(string makerCode)
        {
            if (string.IsNullOrEmpty(makerCode)) return new List<DataClassInfo>();

            string cleanSearch = makerCode.Trim();
            var builder = Builders<DataRegistration>.Filter;

            var filter = builder.Or(
                builder.Regex(x => x.makerCode, new MongoDB.Bson.BsonRegularExpression(cleanSearch, "i")),
                builder.Regex(x => x.documentName, new MongoDB.Bson.BsonRegularExpression(cleanSearch, "i"))
            );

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

            return _collection.Find(filter)
                              .Project(projection)
                              .SortByDescending(x => x.updatedAt)
                              .ToList();
        }
    }
}