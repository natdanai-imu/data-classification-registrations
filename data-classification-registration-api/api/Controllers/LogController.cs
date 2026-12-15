using Microsoft.AspNetCore.Mvc;
using api.Interfaces;
using api.Models;

namespace api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuditLogController : ControllerBase
    {
        private readonly IAuditLogService _auditLogService;

        public AuditLogController(IAuditLogService auditLogService)
        {
            _auditLogService = auditLogService;
        }

        [HttpGet("activity")]
        public IActionResult GetActivityLogs([FromQuery] QueryParameters? queryParams)
        {
            var result = _auditLogService.GetActivityLogReport(queryParams ?? new QueryParameters());
            return Ok(result);
        }

        [HttpGet("auditlog")]
        public IActionResult GetAuditLogs([FromQuery] QueryParameters? queryParams)
        {
            var result = _auditLogService.GetAuditLogReport(queryParams ?? new QueryParameters());
            return Ok(result);
        }
    }
}