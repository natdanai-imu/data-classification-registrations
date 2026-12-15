using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using api.Interfaces;
using api.Models;
using api.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using Moq;
using Xunit;

namespace api.Tests.Services
{
    public class RegistrationServiceTests
    {
        private readonly Mock<IRegistrationRepository> _repoMock;
        private readonly Mock<IAuditLogService> _auditLogMock;
        private readonly Mock<IActivityLogService> _activityLogMock;
        private readonly Mock<IMongoDatabase> _dbMock;
        private readonly Mock<ILogger<RegistrationService>> _loggerMock;
        private readonly Mock<IMongoCollection<BsonDocument>> _deletedColMock;
        private readonly Mock<IMongoCollection<DataRegistration>> _registrationColMock;
        private readonly Mock<IMongoCollection<BsonDocument>> _statusColMock;
        private readonly Mock<IMongoCollection<BsonDocument>> _constantColMock;
        private readonly Mock<IMongoCollection<BsonDocument>> _docTypeColMock;

        public RegistrationServiceTests()
        {
            _repoMock = new Mock<IRegistrationRepository>();
            _auditLogMock = new Mock<IAuditLogService>();
            _activityLogMock = new Mock<IActivityLogService>();
            _dbMock = new Mock<IMongoDatabase>();
            _loggerMock = new Mock<ILogger<RegistrationService>>();

            _deletedColMock = new Mock<IMongoCollection<BsonDocument>>();
            _registrationColMock = new Mock<IMongoCollection<DataRegistration>>();
            _statusColMock = new Mock<IMongoCollection<BsonDocument>>();
            _constantColMock = new Mock<IMongoCollection<BsonDocument>>();
            _docTypeColMock = new Mock<IMongoCollection<BsonDocument>>();

            // Setup workflow status configs mock in Mongo
            var statusList = new List<BsonDocument>
            {
                new BsonDocument { { "key", "Status_MA01" }, { "allowedNextStatuses", new BsonArray { "CK01" } } },
                new BsonDocument { { "key", "Status_CK01" }, { "allowedNextStatuses", new BsonArray { "BU01", "CK02", "MA02" } } },
                new BsonDocument { { "key", "Status_BU01" }, { "allowedNextStatuses", new BsonArray { "BU02", "BU03", "MA03" } } }
            };
            MongoMockHelper.SetupFind(_statusColMock, statusList);
            MongoMockHelper.SetupFind(_constantColMock, new List<BsonDocument>());
            MongoMockHelper.SetupFind(_docTypeColMock, new List<BsonDocument>());

            _dbMock.Setup(x => x.GetCollection<BsonDocument>("workflow_status_configs", null)).Returns(_statusColMock.Object);
            _dbMock.Setup(x => x.GetCollection<BsonDocument>("deleted_registrations", null)).Returns(_deletedColMock.Object);
            _dbMock.Setup(x => x.GetCollection<BsonDocument>("system_constant_settings", null)).Returns(_constantColMock.Object);
            _dbMock.Setup(x => x.GetCollection<BsonDocument>("excel_template_mappings", null)).Returns(new Mock<IMongoCollection<BsonDocument>>().Object);
            _dbMock.Setup(x => x.GetCollection<BsonDocument>("activityLogs", null)).Returns(new Mock<IMongoCollection<BsonDocument>>().Object);
            _dbMock.Setup(x => x.GetCollection<BsonDocument>("documenttypes", null)).Returns(_docTypeColMock.Object);
            _dbMock.Setup(x => x.GetCollection<api.Models.NotifyLog>("notifyLogs", null)).Returns(new Mock<IMongoCollection<api.Models.NotifyLog>>().Object);
            _dbMock.Setup(x => x.GetCollection<DataRegistration>("registrations", null)).Returns(_registrationColMock.Object);
        }

        private static DataRegistration CreateTestRegistration(string? id = null, string status = "MA01")
        {
            return new DataRegistration
            {
                Id = id ?? ObjectId.GenerateNewId().ToString(),
                makerName = "TestMaker",
                departMent = "ACCT",
                ropaId = "ROPA-001",
                documentName = "Test Document",
                documentType = "Electronic",
                hasCopies = "No",
                dataDescription = "Description",
                purPose = "Testing",
                classificationLevel = "ข้อมูลทั่วไป",
                classificationReason = "Internal",
                dataRole = "Data Owner",
                associatedOwnerDept = "-",
                acquisitionMethod = "Created",
                sourceFrom = "-",
                storageSystemsCmdb = new List<string>(),
                validateStatus = status
            };
        }

        private RegistrationService CreateService()
        {
            return new RegistrationService(
                _repoMock.Object,
                _auditLogMock.Object,
                _activityLogMock.Object,
                _dbMock.Object,
                _loggerMock.Object
            );
        }

        [Fact]
        public async Task SaveFormRegistration_TwoLetterDepartment_UsesExactPrefixWithoutXX()
        {
            // Arrange
            var service = CreateService();
            _repoMock.Setup(x => x.GetNextSequence("HR", 2026)).Returns(1);

            var input = new DataRegistrationDtos
            {
                LoginName = "test_maker",
                DepartMent = "HR",
                DocumentName = "สัญญาจ้างงาน",
                DocumentDate = new DateTime(2026, 1, 1),
                DataRole = "Data Owner"
            };

            // Act
            var result = await service.SaveFormRegistration(input);

            // Assert
            result.Should().NotBeNull();
            result!.departMent.Should().Be("HR");
            result.year.Should().Be(2026);
            result.sequenceNumber.Should().Be(1);
            result.makerCode.Should().Be("test_maker");
            _repoMock.Verify(x => x.GetNextSequence("HR", 2026), Times.Once);
        }

        [Fact]
        public async Task SaveFormRegistration_BuddhistYear_ConvertsToChristianEra()
        {
            // Arrange
            var service = CreateService();
            _repoMock.Setup(x => x.GetNextSequence("ACCT", 2026)).Returns(5);

            var input = new DataRegistrationDtos
            {
                LoginName = "test_maker",
                DepartMent = "ACCT",
                DocumentName = "ใบสำคัญรับเงิน",
                DocumentDate = new DateTime(2569, 5, 20), // Buddhist year 2569 -> CE 2026
                DataRole = "Data Owner"
            };

            // Act
            var result = await service.SaveFormRegistration(input);

            // Assert
            result.Should().NotBeNull();
            result!.year.Should().Be(2026);
            result.sequenceNumber.Should().Be(5);
            result.makerCode.Should().Be("test_maker");
            _repoMock.Verify(x => x.GetNextSequence("ACCT", 2026), Times.Once);
        }

        [Fact]
        public async Task SaveFormRegistration_DataUser_SetsRetentionToZero()
        {
            // Arrange
            var service = CreateService();
            _repoMock.Setup(x => x.GetNextSequence(It.IsAny<string>(), It.IsAny<int>())).Returns(1);

            var input = new DataRegistrationDtos
            {
                LoginName = "test_user",
                DepartMent = "ACCT",
                DocumentName = "รายงานสรุป",
                DataRole = "Data User",
                RetentionPeriodHardCopy = 24,
                RetentionPeriodElectronic = 36,
                AssociatedOwnerDept = new List<string> { "HR", "Finance" }
            };

            // Act
            var result = await service.SaveFormRegistration(input);

            // Assert
            result.Should().NotBeNull();
            result!.retentionPeriodHardCopy.Should().Be(0);
            result.retentionPeriodElectronic.Should().Be(0);
            result.associatedOwnerDept.Should().Be("HR, Finance");
        }

        [Fact]
        public async Task SubmitToChecker_ValidTransition_FromMA01ToCK01_ReturnsTrue()
        {
            // Arrange
            var service = CreateService();
            var docId = ObjectId.GenerateNewId().ToString();
            var entity = CreateTestRegistration(docId, "MA01");

            _repoMock.Setup(x => x.GetById(docId)).Returns(entity);

            // Act
            var result = await service.SubmitToChecker(docId, "Maker1");

            // Assert
            result.Should().BeTrue();
            entity.validateStatus.Should().Be("CK01");
            _repoMock.Verify(x => x.Update(It.Is<DataRegistration>(e => e.validateStatus == "CK01")), Times.Once);
            _auditLogMock.Verify(x => x.LogActivityAsync(
                docId, "MA01", "CK01", "Maker1",
                "Registration Submitted to Checker", "Registration", "Success", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<BsonDocument?>()
            ), Times.Once);
        }

        [Fact]
        public async Task SubmitToChecker_InvalidTransition_ReturnsFalse()
        {
            // Arrange
            var service = CreateService();
            var docId = ObjectId.GenerateNewId().ToString();
            var entity = CreateTestRegistration(docId, "BU02"); // BU02 cannot transition to CK01

            _repoMock.Setup(x => x.GetById(docId)).Returns(entity);

            // Act
            var result = await service.SubmitToChecker(docId, "Maker1");

            // Assert
            result.Should().BeFalse();
            entity.validateStatus.Should().Be("BU02");
        }

        [Fact]
        public async Task CheckerApproveRegistration_ValidTransition_SetsBU01()
        {
            // Arrange
            var service = CreateService();
            var docId = ObjectId.GenerateNewId().ToString();
            var entity = CreateTestRegistration(docId, "CK01");

            _repoMock.Setup(x => x.GetById(docId)).Returns(entity);

            // Act
            var result = await service.CheckerApproveRegistration(docId, "CheckerName");

            // Assert
            result.Should().BeTrue();
            entity.validateStatus.Should().Be("BU01");
            _auditLogMock.Verify(x => x.LogActivityAsync(
                docId, "CK01", "BU01", "CheckerName",
                "Registration Approved by Checker", "Registration", "Success", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<BsonDocument?>()
            ), Times.Once);
        }

        [Fact]
        public async Task BuHeadApproveRegistration_ValidTransition_SetsBU02()
        {
            // Arrange
            var service = CreateService();
            var docId = ObjectId.GenerateNewId().ToString();
            var entity = CreateTestRegistration(docId, "BU01");

            _repoMock.Setup(x => x.GetById(docId)).Returns(entity);

            // Act
            var result = await service.BuHeadApproveRegistration(docId, "BuHeadName");

            // Assert
            result.Should().BeTrue();
            entity.validateStatus.Should().Be("BU02");
            _auditLogMock.Verify(x => x.LogActivityAsync(
                docId, "BU01", "BU02", "BuHeadName",
                "Registration Approved by BU Head", "Registration", "Success", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<BsonDocument?>()
            ), Times.Once);
        }

        [Fact]
        public async Task DeleteData_TakesSnapshotBackup_BeforeDeleting()
        {
            // Arrange
            var service = CreateService();
            var docId = ObjectId.GenerateNewId().ToString();
            var entity = CreateTestRegistration(docId, "MA01");

            _repoMock.Setup(x => x.GetById(docId)).Returns(entity);
            MongoMockHelper.SetupFind(_registrationColMock, new List<DataRegistration> { entity });
            _registrationColMock.Setup(x => x.DeleteOneAsync(
                It.IsAny<FilterDefinition<DataRegistration>>(),
                It.IsAny<CancellationToken>()
            )).ReturnsAsync(new DeleteResult.Acknowledged(1));

            // Act
            var result = await service.DeleteData(docId);

            // Assert
            result.Should().BeTrue();
            _deletedColMock.Verify(x => x.InsertOneAsync(
                It.Is<BsonDocument>(doc => doc["registrationId"] == docId && doc["action"] == "Hard Delete & Archived"),
                It.IsAny<InsertOneOptions>(),
                It.IsAny<CancellationToken>()
            ), Times.Once);

            _registrationColMock.Verify(x => x.DeleteOneAsync(
                It.IsAny<FilterDefinition<DataRegistration>>(),
                It.IsAny<CancellationToken>()
            ), Times.Once);
            _auditLogMock.Verify(x => x.LogActivityAsync(
                It.IsAny<string>(), "DocumentName:Test Document", "Status: Permanently Deleted", "TestMaker", "Hard Delete Registration", "Registration", "Success", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<BsonDocument?>()
            ), Times.Once);
        }

        [Fact]
        public async Task CloneDataMultipleAsync_ClonesToNewYear_WithNewMakerCode()
        {
            // Arrange
            var service = CreateService();
            var sourceId = ObjectId.GenerateNewId().ToString();
            var sourceEntity = CreateTestRegistration(sourceId, "BU02");
            sourceEntity.makerCode = "ACCT-2025-001";
            sourceEntity.departMent = "ACCT";
            sourceEntity.documentName = "นโยบายบุคลากร";

            _repoMock.Setup(x => x.GetById(sourceId)).Returns(sourceEntity);
            _repoMock.Setup(x => x.GetNextSequence("ACCT", 2026)).Returns(10);

            // Act
            var clonedCount = await service.CloneDataMultipleAsync(new List<string> { sourceId }, 2026, "ClonerUser");

            // Assert
            clonedCount.Should().Be(1);
            _repoMock.Verify(x => x.InsertAsync(It.Is<DataRegistration>(clone =>
                clone.year == 2026 &&
                clone.sequenceNumber == 10 &&
                clone.makerCode == "ClonerUser" &&
                clone.documentName == "นโยบายบุคลากร (สำเนา)" &&
                clone.validateStatus == "MA01" &&
                clone.hasCopies == "No"  // Preserve ค่าเดิมจากต้นฉบับ
            )), Times.Once);
        }
    }
}
