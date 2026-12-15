using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using api.Interfaces;
using Microsoft.Extensions.Logging;

namespace api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReportController : ControllerBase
    {
        private readonly IReportService _reportService;
        private readonly ILogger<ReportController> _logger;

        public ReportController(IReportService reportService, ILogger<ReportController> logger)
        {
            _reportService = reportService;
            _logger = logger;
        }

        /// <summary> Activity Log Report</summary>
        [HttpGet("activity-log")]
        public async Task<IActionResult> GetActivityLogReport(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] string? user,
            [FromQuery] string? activity,
            [FromQuery] string? result,
            [FromQuery] string? department,
            [FromQuery] int? pageNumber,
            [FromQuery] int? pageSize)
        {
            try
            {
                var reportData = await _reportService.GetActivityLogReportAsync(startDate, endDate, user, activity, result, department, pageNumber, pageSize);
                return Ok(new { status = "Success", total = reportData.Count, data = reportData });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[Activity Log Report Error]: {ex.Message}");
                return StatusCode(500, new { status = "error", message = "เกิดข้อผิดพลาดในการดึงรายงาน Activity Log" });
            }
        }

        /// <summary> Data Classification Progress Report (EDO Only)</summary>
        [HttpGet("classification-progress")]
        public async Task<IActionResult> GetDataClassificationProgressReport([FromQuery] int? year, [FromQuery] string? l1)
        {
            try
            {
                var reportData = await _reportService.GetDataClassificationProgressReportAsync(year, l1);
                return Ok(new { status = "Success", data = reportData });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[Data Classification Progress Report Error]: {ex.Message}");
                return StatusCode(500, new { status = "error", message = "เกิดข้อผิดพลาดในการดึงรายงานความคืบหน้า Data Classification" });
            }
        }

        /// <summary> Data Destruction Progress Report</summary>
        [HttpGet("destruction-progress")]
        public async Task<IActionResult> GetDataDestructionProgressReport([FromQuery] int? year, [FromQuery] string? l1)
        {
            try
            {
                var reportData = await _reportService.GetDataDestructionProgressReportAsync(year, l1);
                return Ok(new { status = "Success", data = reportData });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[Data Destruction Progress Report Error]: {ex.Message}");
                return StatusCode(500, new { status = "error", message = "เกิดข้อผิดพลาดในการดึงรายงานความคืบหน้าการทำลายข้อมูล" });
            }
        }

        /// <summary> Overdue Destruction Report</summary>
        [HttpGet("overdue-destruction")]
        public async Task<IActionResult> GetOverdueDestructionReport(
            [FromQuery] string? bu,
            [FromQuery] int? year,
            [FromQuery] int? month,
            [FromQuery] string? status)
        {
            try
            {
                var reportData = await _reportService.GetOverdueDestructionReportAsync(bu, year, month, status);
                return Ok(new { status = "Success", total = reportData.Count, data = reportData });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[Overdue Destruction Report Error]: {ex.Message}");
                return StatusCode(500, new { status = "error", message = "เกิดข้อผิดพลาดในการดึงรายงานรายการทำลายเกินกำหนด" });
            }
        }

        /// <summary> Missing Evidence Report</summary>
        [HttpGet("missing-evidence")]
        public async Task<IActionResult> GetMissingEvidenceReport(
            [FromQuery] string? bu,
            [FromQuery] int? year,
            [FromQuery] int? month,
            [FromQuery] string? status)
        {
            try
            {
                var reportData = await _reportService.GetMissingEvidenceReportAsync(bu, year, month, status);
                return Ok(new { status = "Success", total = reportData.Count, data = reportData });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[Missing Evidence Report Error]: {ex.Message}");
                return StatusCode(500, new { status = "error", message = "เกิดข้อผิดพลาดในการดึงรายงานรายการลบทำลายที่ยังขาดหลักฐาน" });
            }
        }

        /// <summary> Audit Log Report</summary>
        [HttpGet("audit-log")]
        [HttpGet("audit-log-report")]
        public async Task<IActionResult> GetAuditLogReport(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] string? user,
            [FromQuery] string? severity,
            [FromQuery] string? action,
            [FromQuery] int? pageNumber,
            [FromQuery] int? pageSize)
        {
            try
            {
                var reportData = await _reportService.GetAuditLogReportAsync(startDate, endDate, user, severity, action, pageNumber, pageSize);
                return Ok(new { status = "Success", total = reportData.Count, data = reportData });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[Audit Log Report Error]: {ex.Message}");
                return StatusCode(500, new { status = "error", message = "เกิดข้อผิดพลาดในการดึงรายงาน Audit Log" });
            }
        }
    }
}