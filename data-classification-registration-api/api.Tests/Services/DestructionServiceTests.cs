using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using api.Interfaces;
using api.Models;
using api.Models.datadestruction;
using api.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using Moq;
using Xunit;

namespace api.Tests.Services
{
    public class DestructionServiceTests
    {
        private readonly Mock<IRegistrationRepository> _registrationRepoMock;
        private readonly Mock<IDestructionRepository> _destructionRepoMock;
        private readonly Mock<IAuditLogService> _auditLogMock;
        private readonly Mock<IActivityLogService> _activityLogMock;
        private readonly Mock<IConfiguration> _configMock;
        private readonly Mock<IMongoDatabase> _dbMock;
        private readonly Mock<ILogger<DestructionService>> _loggerMock;

        private readonly Mock<IMongoCollection<DataDestruction>> _destructColMock;
        private readonly Mock<IMongoCollection<DataRegistration>> _regisColMock;
        private readonly Mock<IMongoCollection<BsonDocument>> _deletedColMock;
        private readonly Mock<IMongoCollection<BsonDocument>> _evidenceColMock;
        private readonly Mock<IMongoCollection<BsonDocument>> _statusColMock;
        private readonly Mock<IMongoCollection<BsonDocument>> _deptColMock;

        public DestructionServiceTests()
        {
            _registrationRepoMock = new Mock<IRegistrationRepository>();
            _destructionRepoMock = new Mock<IDestructionRepository>();
            _auditLogMock = new Mock<IAuditLogService>();
            _activityLogMock = new Mock<IActivityLogService>();
            _configMock = new Mock<IConfiguration>();
            _dbMock = new Mock<IMongoDatabase>();
            _loggerMock = new Mock<ILogger<DestructionService>>();

            _destructColMock = new Mock<IMongoCollection<DataDestruction>>();
            _regisColMock = new Mock<IMongoCollection<DataRegistration>>();
            _deletedColMock = new Mock<IMongoCollection<BsonDocument>>();
            _evidenceColMock = new Mock<IMongoCollection<BsonDocument>>();
            _statusColMock = new Mock<IMongoCollection<BsonDocument>>();
            _deptColMock = new Mock<IMongoCollection<BsonDocument>>();

            // Status transitions mock
            var statusList = new List<BsonDocument>
            {
                new BsonDocument { { "key", "Status_DS01" }, { "allowedNextStatuses", new BsonArray { "DS02", "REJ" } } },
                new BsonDocument { { "key", "Status_DS02" }, { "allowedNextStatuses", new BsonArray { "DESTROYED", "REJ" } } }
            };
            MongoMockHelper.SetupFind(_statusColMock, statusList);
            MongoMockHelper.SetupFind(_deptColMock, new List<BsonDocument>());
            MongoMockHelper.SetupFind(_destructColMock, new List<DataDestruction>());

            _dbMock.Setup(x => x.GetCollection<BsonDocument>("workflow_status_configs", null)).Returns(_statusColMock.Object);
            _dbMock.Setup(x => x.GetCollection<BsonDocument>("department_level", null)).Returns(_deptColMock.Object);
            _dbMock.Setup(x => x.GetCollection<BsonDocument>("deleted_destructions", null)).Returns(_deletedColMock.Object);
            _dbMock.Setup(x => x.GetCollection<BsonDocument>("evidences", null)).Returns(_evidenceColMock.Object);
            _dbMock.Setup(x => x.GetCollection<DataDestruction>("destructions", null)).Returns(_destructColMock.Object);
            _dbMock.Setup(x => x.GetCollection<DataRegistration>("registrations", null)).Returns(_regisColMock.Object);
        }

        private static DataRegistration CreateTestRegistration(string? id = null, string status = "MA01")
        {
            return new DataRegistration
            {
                Id = id ?? ObjectId.GenerateNewId().ToString(),
                makerName = "Maker",
                departMent = "IT",
                ropaId = "ROPA-1",
                documentName = "Draft Doc",
                documentType = "Electronic",
                hasCopies = "No",
                dataDescription = "Description",
                purPose = "Testing",
                classificationLevel = "ข้อมูลทั่วไป",
                classificationReason = "Reason",
                dataRole = "Data Owner",
                associatedOwnerDept = "-",
                acquisitionMethod = "Created",
                sourceFrom = "-",
                storageSystemsCmdb = new List<string>(),
                validateStatus = status
            };
        }

        private DestructionService CreateService()
        {
            return new DestructionService(
                _registrationRepoMock.Object,
                _destructionRepoMock.Object,
                _auditLogMock.Object,
                _activityLogMock.Object,
                _dbMock.Object,
                _loggerMock.Object
            );
        }

        [Fact]
        public async Task SaveDestructionFormAsync_InvalidStatus_ThrowsInvalidOperationException()
        {
            // Arrange
            var service = CreateService();
            var regId = ObjectId.GenerateNewId().ToString();

            var reg = CreateTestRegistration(regId, "MA01");
            _registrationRepoMock.Setup(x => x.GetById(regId)).Returns(reg);

            var input = new CreateDestructionDto
            {
                registrationId = regId,
                isExecuted = "No",
                recordCount = "100",
                destructionMethod = "Shred",
                makerName = "Maker",
                checkerName = "Checker",
                buHeadName = "BUHead",
                remark = "Test"
            };

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.SaveDestructionFormAsync(input));
        }

        [Fact]
        public async Task SaveDestructionFormAsync_ExpiredStatus_InsertsWithSnapshotData()
        {
            // Arrange
            var service = CreateService();
            var regId = ObjectId.GenerateNewId().ToString();

            var reg = CreateTestRegistration(regId, "DS05");
            reg.documentName = "Expired Policy";
            reg.makerCode = "IT-2024-001";
            reg.ropaId = "ROPA-EXP1";

            var destructionRecord = new DataDestruction
            {
                RegistrationId = regId,
                Status = "Expired",
                ValidateStatus = "DS05",
                DocumentName = "Expired Policy",
                MakerCode = "IT-2024-001"
            };
            MongoMockHelper.SetupFind(_destructColMock, new List<DataDestruction> { destructionRecord });

            _registrationRepoMock.Setup(x => x.GetById(regId)).Returns(reg);

            var input = new CreateDestructionDto
            {
                registrationId = regId,
                isExecuted = "Yes",
                destructionDate = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                recordCount = "500",
                destructionMethod = "Delete from DB",
                makerName = "Maker1",
                checkerName = "Checker1",
                buHeadName = "BU1",
                remark = "Destruction due to retention expiration"
            };

            // Act
            var result = await service.SaveDestructionFormAsync(input);

            // Assert
            result.Should().NotBeNull();
            result.validateStatus.Should().Be("DS01");
            result.documentName.Should().Be("Expired Policy");

            _destructColMock.Verify(x => x.UpdateOneAsync(
                It.IsAny<FilterDefinition<DataDestruction>>(),
                It.IsAny<UpdateDefinition<DataDestruction>>(),
                It.IsAny<UpdateOptions>(),
                It.IsAny<CancellationToken>()
            ), Times.Once);
        }

        [Fact]
        public async Task BuHeadApproveDestruction_SavesBackupToDeletedDestructions_AndSetsDestroyed()
        {
            // Arrange
            var service = CreateService();
            var destructId = ObjectId.GenerateNewId().ToString();
            var regId = ObjectId.GenerateNewId().ToString();

            var destruct = new DataDestruction
            {
                Id = destructId,
                RegistrationId = regId,
                MakerCode = "IT-2024-001",
                DocumentName = "Policy Document",
                ValidateStatus = "DS02"
            };

            var reg = CreateTestRegistration(regId, "DS02");
            reg.documentName = "Policy Document";
            reg.makerCode = "IT-2024-001";

            MongoMockHelper.SetupFind(_destructColMock, new List<DataDestruction> { destruct });
            _registrationRepoMock.Setup(x => x.GetById(regId)).Returns(reg);

            // Act
            var result = await service.BuHeadApproveDestruction(destructId, "ApproverBUHead");

            // Assert
            result.Should().BeTrue();
            destruct.ValidateStatus.Should().Be("DESTROYED");

            // Verify backup in deleted_destructions collection
            _deletedColMock.Verify(x => x.InsertOneAsync(
                It.Is<BsonDocument>(doc =>
                    doc["destructionId"] == destructId &&
                    doc["registrationId"] == regId &&
                    doc["action"] == "DESTROYED" &&
                    doc["fullSnapshotData"] != null
                ),
                It.IsAny<InsertOneOptions>(),
                It.IsAny<CancellationToken>()
            ), Times.Once);

            _destructColMock.Verify(x => x.ReplaceOneAsync(
                It.IsAny<FilterDefinition<DataDestruction>>(),
                It.Is<DataDestruction>(d => d.ValidateStatus == "DESTROYED"),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()
            ), Times.Once);
            _auditLogMock.Verify(x => x.LogActivityAsync(
                It.IsAny<string>(), "DS02", "DESTROYED", "ApproverBUHead",
                "BU Head Approve Destruction", "Destruction", "Success", It.IsAny<string>(), It.IsAny<string>()
            ), Times.Once);
        }

        [Fact]
        public void GetDestructionSchedule_WithValidParams_ReturnsList()
        {
            // Arrange
            var service = CreateService();
            var dummyList = new List<DataDestruction>
            {
                new DataDestruction
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    RegistrationId = ObjectId.GenerateNewId().ToString(),
                    MakerCode = "HR-2026-001",
                    DocumentName = "สัญญาจ้าง",
                    ValidateStatus = "DS01"
                }
            };
            MongoMockHelper.SetupFind(_destructColMock, dummyList);

            var queryParams = new QueryParameters { pageSize = 10 };

            // Act
            var result = service.GetDestructionSchedule(queryParams);

            // Assert
            result.Should().NotBeNull();
            var list = result as List<DataDestruction>;
            list.Should().NotBeNull();
            list!.Count.Should().Be(1);
            list[0].MakerCode.Should().Be("HR-2026-001");
        }
    }
}
