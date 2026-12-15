using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using api.Models;
using api.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DestructionController : ControllerBase
    {
        private readonly IDestructionService _destructionService;
        private readonly ILogger<DestructionController> _logger;

        public DestructionController(IDestructionService destructionService, ILogger<DestructionController> logger)
        {
            _destructionService = destructionService;
            _logger = logger;
        }
        private string GetCurrentFullName(string fallback = "System")
        {
            return User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
                ?? User.FindFirst("name")?.Value
                ?? User.FindFirst("fullName")?.Value
                ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.UniqueName)?.Value
                ?? User.FindFirst("username")?.Value
                ?? fallback;
        }

        private string GetCurrentUsername(string fallback = "System User")
        {
            return User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.UniqueName)?.Value
                ?? User.FindFirst("username")?.Value
                ?? User.FindFirst("preferred_username")?.Value
                ?? User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
                ?? User.FindFirst("name")?.Value
                ?? fallback;
        }

        private string GetCurrentUserRole(string fallback = "Approver")
        {
            return User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
                ?? User.FindFirst("role")?.Value
                ?? User.FindFirst("Role")?.Value
                ?? fallback;
        }

        /// <summary>
        /// Department-Scoped: คืน departmentCode ของผู้ใช้ใช้กรองรายการ
        /// ยกเว้น SuperAdmin/Admin ให้ดูข้ามแผนก (คืน null)
        /// ส่วน BUHead, Maker, Checker, Viewer, Auditor จะเห็นเฉพาะแผนกตัวเอง
        /// </summary>
        private string? GetScopedDepartment()
        {
            var role = GetCurrentUserRole();
            if (role == "SuperAdmin" || role == "Admin")
                return null; // เฉพาะ Admin/SuperAdmin ที่ดูได้ทุกแผนก

            var dept = User.FindFirst("departmentCode")?.Value
                ?? User.FindFirst("department")?.Value
                ?? User.FindFirst("Department")?.Value;
            return string.IsNullOrWhiteSpace(dept) ? null : dept;
        }

        public class ActionRequestDto
        {
            public string? Remark { get; set; }
        }

        [HttpPost("submit-destruction/{id}")]
        public async Task<IActionResult> SubmitDestructionForm([FromRoute] string id, [FromBody] CreateDestructionDto dto)
        {
            try
            {
                if (dto == null)
                {
                    return BadRequest(new { status = "error", message = "ข้อมูลการทำลายไม่ถูกต้อง หรือรูปแบบ JSON ไม่ตรงกับที่ระบบต้องการ" });
                }

                if (dto.evidenceFiles == null || !dto.evidenceFiles.Any())
                {
                    return BadRequest(new
                    {
                        status = "error",
                        message = "กรุณาแนบไฟล์หลักฐานการทำลายข้อมูลอย่างน้อย 1 ไฟล์"
                    });
                }

                if (string.IsNullOrWhiteSpace(id))
                {
                    return BadRequest(new { status = "error", message = "กรุณาระบุ Registration ID ใน URL" });
                }

                dto.registrationId = id;
                dto.makerName = GetCurrentUsername("System User");
                var result = await _destructionService.SaveDestructionFormAsync(dto);

                return Ok(new { status = "Success", message = "บันทึกคำขอทำลายข้อมูลสำเร็จ", data = result });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { status = "error", message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { status = "error", message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[Destruction Error]: {ex.Message}");
                return StatusCode(500, new { status = "error", message = "เกิดข้อผิดพลาดภายในระบบในการประมวลผลฟอร์มทำลาย" });
            }
        }

        [HttpGet("")]
        [HttpGet("schedule")]
        public IActionResult GetDestructionSchedule([FromQuery] QueryParameters? queryParams)
        {
            try
            {
                // Department-Scoped: กรองตามแผนกผู้ใช้ (ยกเว้น SuperAdmin/BUHead)
                var qp = queryParams ?? new QueryParameters();
                var scoped = GetScopedDepartment();
                if (scoped != null && string.IsNullOrWhiteSpace(qp.departMent))
                    qp.departMent = scoped;

                var result = _destructionService.GetDestructionSchedule(qp);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[GetDestructionSchedule Error]: {ex.Message}");
                return StatusCode(500, new { status = "error", message = $"เกิดข้อผิดพลาดภายในระบบ: {ex.Message}" });
            }
        }

        [HttpGet("schedule/{id}")]
        public async Task<IActionResult> GetDestructionScheduleById([FromRoute] string id)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    return BadRequest(new { status = "fail", message = "กรุณาระบุ ID ที่ต้องการค้นหา" });
                }

                var result = await _destructionService.GetDestructionScheduleByIdAsync(id.Trim());

                if (result == null)
                {
                    return NotFound(new { status = "fail", message = $"ไม่พบข้อมูลที่ตรงกับ ID: {id} ในระบบ" });
                }
                var historyLogs = await _destructionService.GetDestructionHistoryAsync(id.Trim());

                return Ok(new
                {
                    status = "success",
                    data = result,
                    history = historyLogs
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { status = "error", message = $"เกิดข้อผิดพลาดภายในระบบ: {ex.Message}" });
            }
        }

        [HttpPost("checker/approve/{id}")]
        public async Task<IActionResult> Approve(string id)
        {
            string name = GetCurrentFullName("System-Checker");
            var success = await _destructionService.CheckerApproveDestruction(id, name);
            if (!success) return BadRequest(new { status = "fail" });
            return Ok("pass");
        }

        [HttpPost("checker/reject/{id}")]
        public async Task<IActionResult> Reject(string id, [FromBody] ActionRequestDto request)
        {
            string name = GetCurrentFullName("System-Checker");
            var success = await _destructionService.RejectDestruction(id, name, "Checker", request.Remark);
            if (!success) return BadRequest(new { status = "fail" });
            return Ok("pass");
        }

        [HttpPost("checker/return/{id}")]
        public async Task<IActionResult> Return(string id, [FromBody] ActionRequestDto request)
        {
            string name = GetCurrentFullName("System-Checker");
            var success = await _destructionService.ReturnDestruction(id, name, "Checker", request.Remark);
            if (!success) return BadRequest(new { status = "fail" });
            return Ok("pass");
        }

        [HttpPost("buhead/approve/{id}")]
        public async Task<IActionResult> BuHeadApprove(string id)
        {
            string name = GetCurrentFullName("System-BUHead");
            var success = await _destructionService.BuHeadApproveDestruction(id, name);
            if (!success) return BadRequest(new { status = "fail" });
            return Ok("pass");
        }

        [HttpPost("buhead/reject/{id}")]
        public async Task<IActionResult> BuHeadReject(string id, [FromBody] ActionRequestDto request)
        {
            string name = GetCurrentFullName("System-BUHead");
            var success = await _destructionService.RejectDestruction(id, name, "BU Head", request.Remark);
            if (!success) return BadRequest(new { status = "fail" });
            return Ok("pass");
        }

        [HttpPost("buhead/return/{id}")]
        public async Task<IActionResult> BuHeadReturn(string id, [FromBody] ActionRequestDto request)
        {
            string name = GetCurrentFullName("System-BUHead");
            var success = await _destructionService.ReturnDestruction(id, name, "BU Head", request.Remark);
            if (!success) return BadRequest(new { status = "fail" });
            return Ok("pass");
        }

        [HttpGet("pending-buhead")]
        [Authorize(Roles = "BUHead,AdminEDO")]
        public IActionResult GetPendingBuHeadApprovals()
        {
            var result = _destructionService.GetPendingBuHeadApprovals();
            return Ok(new { total = result.Count, items = result });
        }

        [HttpGet("pending-destruction-inbox")]
        public IActionResult GetViewInboxDestruction([FromQuery] string? checkCode, [FromQuery] string? buHeadCode, [FromQuery] string? role)
        {
            var list = _destructionService.GetViewInboxDestruction(checkCode, buHeadCode, role);
            return Ok(list);
        }

        [HttpGet("dashboard")]
        public IActionResult GetDestructionDashboard([FromQuery] string? filter)
        {
            var dashboardData = _destructionService.GetDestructionDashboard(filter);
            return Ok(dashboardData);
        }
    }
}