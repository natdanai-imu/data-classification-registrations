using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using api.Controllers;
using api.Interfaces;
using api.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace api.Tests.Controllers
{
    public class RegistrationControllerTests
    {
        private readonly Mock<IRegistrationService> _regisServiceMock;
        private readonly Mock<IMasterService> _masterServiceMock;
        private readonly Mock<IAuditLogService> _auditLogMock;
        private readonly Mock<ILogger<RegistrationController>> _loggerMock;

        public RegistrationControllerTests()
        {
            _regisServiceMock = new Mock<IRegistrationService>();
            _masterServiceMock = new Mock<IMasterService>();
            _auditLogMock = new Mock<IAuditLogService>();
            _loggerMock = new Mock<ILogger<RegistrationController>>();
        }

        private RegistrationController CreateController(string userName = "TestUser")
        {
            var controller = new RegistrationController(
                _regisServiceMock.Object,
                _masterServiceMock.Object,
                _auditLogMock.Object,
                _loggerMock.Object
            );

            var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Name, userName),
                new Claim(ClaimTypes.Email, "user@test.com")
            }, "TestAuth"));

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };

            return controller;
        }

        [Fact]
        public async Task EditSaveDataClass_EmptyId_ReturnsBadRequest()
        {
            // Arrange
            var controller = CreateController();
            var input = new DataRegistrationUpdateDto();

            // Act
            var result = await controller.EditSaveDataClass("", input);

            // Assert
            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task EditSaveDataClass_ValidInput_ReturnsOk()
        {
            // Arrange
            var controller = CreateController();
            var docId = "doc_123";
            var input = new DataRegistrationUpdateDto { Id = docId, DocumentName = "Updated Name" };

            _regisServiceMock.Setup(x => x.UpdateData(input)).ReturnsAsync(true);

            // Act
            var result = await controller.EditSaveDataClass(docId, input);

            // Assert
            result.Should().BeOfType<OkObjectResult>();
        }

        [Fact]
        public async Task DeleteDataClassById_EmptyId_ReturnsBadRequest()
        {
            // Arrange
            var controller = CreateController();

            // Act
            var result = await controller.DeleteDataClassById("");

            // Assert
            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task DeleteDataClassById_ValidId_ReturnsOk()
        {
            // Arrange
            var controller = CreateController();
            var docId = "doc_123";

            _regisServiceMock.Setup(x => x.DeleteData(docId)).ReturnsAsync(true);

            // Act
            var result = await controller.DeleteDataClassById(docId);

            // Assert
            result.Should().BeOfType<OkObjectResult>();
        }

        [Fact]
        public async Task SubmitRegistration_Success_ReturnsOk()
        {
            // Arrange
            var controller = CreateController("MakerUser");
            var docId = "doc_123";

            _regisServiceMock.Setup(x => x.SubmitToChecker(docId, "MakerUser")).ReturnsAsync(true);

            // Act
            var result = await controller.SubmitRegistration(docId, "MakerUser");

            // Assert
            result.Should().BeOfType<OkObjectResult>();
        }

        [Fact]
        public async Task CheckerApproveRegistration_Success_ReturnsOk()
        {
            // Arrange
            var controller = CreateController("CheckerUser");
            var docId = "doc_123";

            _regisServiceMock.Setup(x => x.CheckerApproveRegistration(docId, "CheckerUser")).ReturnsAsync(true);

            // Act
            var result = await controller.CheckerApproveRegistration(docId, "CheckerUser");

            // Assert
            result.Should().BeOfType<OkObjectResult>();
        }

        [Fact]
        public async Task BuHeadApproveRegistration_Success_ReturnsOk()
        {
            // Arrange
            var controller = CreateController("BuHeadUser");
            var docId = "doc_123";

            _regisServiceMock.Setup(x => x.BuHeadApproveRegistration(docId, "BuHeadUser")).ReturnsAsync(true);

            // Act
            var result = await controller.BuHeadApproveRegistration(docId, "BuHeadUser");

            // Assert
            result.Should().BeOfType<OkObjectResult>();
        }
    }
}
