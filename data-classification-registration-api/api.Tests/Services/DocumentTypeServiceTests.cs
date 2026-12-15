using System;
using System.Collections.Generic;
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
    public class DocumentTypeServiceTests
    {
        private readonly Mock<IMongoDatabase> _dbMock;
        private readonly Mock<IAuditLogService> _auditLogMock;
        private readonly Mock<ILogger<DocumentTypeService>> _loggerMock;
        private readonly Mock<IMongoCollection<DocumentType>> _collectionMock;

        public DocumentTypeServiceTests()
        {
            _dbMock = new Mock<IMongoDatabase>();
            _auditLogMock = new Mock<IAuditLogService>();
            _loggerMock = new Mock<ILogger<DocumentTypeService>>();
            _collectionMock = new Mock<IMongoCollection<DocumentType>>();

            _dbMock.Setup(x => x.GetCollection<DocumentType>("documenttypes", null))
                   .Returns(_collectionMock.Object);
        }

        private DocumentTypeService CreateService()
        {
            return new DocumentTypeService(_dbMock.Object, _auditLogMock.Object, _loggerMock.Object);
        }

        [Fact]
        public async Task Create_ValidDocumentType_InsertsAndLogsActivity()
        {
            // Arrange
            var service = CreateService();
            var docType = new DocumentType
            {
                DocumentTypeCode = "DOC-001",
                DocumentTypeName = "สัญญาจ้าง",
                ExpireDay = 365
            };

            // Act
            var result = await service.Create(docType);

            // Assert
            result.Should().NotBeNull();
            result.DocumentTypeCode.Should().Be("DOC-001");
            result.Status.Should().Be("Active");

            _collectionMock.Verify(x => x.InsertOne(docType, null, default), Times.Once);
            _auditLogMock.Verify(x => x.LogActivityAsync(
                It.IsAny<string>(), "-", "DOC-001 | สัญญาจ้าง",
                "System", "Create DocumentType", "DocumentType", "Success",
                It.IsAny<string>(), It.IsAny<string>()
            ), Times.Once);
        }
    }
}
