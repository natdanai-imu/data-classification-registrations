using Microsoft.AspNetCore.Mvc;
using api.Interfaces;

namespace api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ClassificationController : ControllerBase
    {
        private readonly IClassificationService _classificationService;

        public ClassificationController(IClassificationService classificationService)
        {
            _classificationService = classificationService;
        }

        private string GetCurrentUsername(string fallback = "System")
        {
            return User.Identity?.Name
                ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("preferred_username")?.Value
                ?? User.FindFirst("name")?.Value
                ?? User.FindFirst("username")?.Value
                ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.UniqueName)?.Value
                ?? fallback;
        }

        private string GetCurrentUserRole(string fallback = "Approver")
        {
            return User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
                ?? User.FindFirst("role")?.Value
                ?? User.FindFirst("Role")?.Value
                ?? fallback;
        }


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

        [HttpGet("pending")]
        public IActionResult GetPendingFiles([FromQuery] string? department, [FromQuery] int? pageNumber, [FromQuery] int? pageSize)
        {
            // Department-Scoped: ถ้าไม่ได้ระบุ department มาเอง ให้ใช้แผนกผู้ใช้
            var scoped = GetScopedDepartment();
            var resolvedDept = !string.IsNullOrWhiteSpace(department) ? department : scoped;
            var result = _classificationService.GetPendingFiles(resolvedDept, pageNumber, pageSize);
            return Ok(result);
        }

        [HttpPost("assign")]
        public IActionResult AssignLevel([FromQuery] string id, [FromQuery] string level)
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(level))
            {
                return BadRequest("กรุณาระบุรหัสไฟล์ (ID) และระดับความลับ (Level) ให้ครบถ้วน");
            }

            var result = _classificationService.UpdateClassification(id, level);
            return Ok(result);
        }

        [HttpPost("approve/{id}")]
        public IActionResult ApproveClassification(string id, [FromQuery] string? approverName, [FromQuery] string? approverRole)
        {
            string resolvedApprover = !string.IsNullOrWhiteSpace(approverName) ? approverName.Trim() : GetCurrentUsername();
            string resolvedRole = !string.IsNullOrWhiteSpace(approverRole) ? approverRole.Trim() : GetCurrentUserRole();

            var result = _classificationService.ApproveClassification(id, resolvedApprover, resolvedRole);
            if (!result) return NotFound(new { message = "ไม่พบข้อมูล หรือเอกสารนี้ไม่อยู่ในสถานะที่จะอนุมัติได้" });
            return Ok(new { message = "อนุมัติชั้นความลับเรียบร้อย สถานะเปลี่ยนเป็น Active แล้ว" });
        }

        [HttpPost("reject/{id}")]
        public IActionResult RejectClassification(string id, [FromQuery] string? approverName, [FromQuery] string? approverRole, [FromQuery] string rejectReason)
        {
            if (string.IsNullOrEmpty(rejectReason)) return BadRequest(new { message = "กรุณาระบุเหตุผลการปฏิเสธด้วยครับ" });

            string resolvedApprover = !string.IsNullOrWhiteSpace(approverName) ? approverName.Trim() : GetCurrentUsername();
            string resolvedRole = !string.IsNullOrWhiteSpace(approverRole) ? approverRole.Trim() : GetCurrentUserRole();

            var result = _classificationService.RejectClassification(id, resolvedApprover, resolvedRole, rejectReason);
            if (!result) return NotFound(new { message = "ไม่พบข้อมูล หรือเอกสารนี้ไม่อยู่ในสถานะที่จะปฏิเสธได้" });
            return Ok(new { message = "ปฏิเสธผลประเมินเรียบร้อย สถานะเปลี่ยนเป็น Rejected แล้ว" });
        }

        [HttpPost("return/{id}")]
        public IActionResult ReturnToMaker(string id, [FromQuery] string? approverName, [FromQuery] string returnReason)
        {
            if (string.IsNullOrEmpty(returnReason)) return BadRequest(new { message = "กรุณาระบุเหตุผลในการส่งกลับด้วยครับ" });

            string resolvedApprover = !string.IsNullOrWhiteSpace(approverName) ? approverName.Trim() : GetCurrentUsername();

            var result = _classificationService.ReturnToMaker(id, resolvedApprover, returnReason);
            if (!result) return NotFound(new { message = "ไม่พบข้อมูล หรือเอกสารนี้ไม่อยู่ในสถานะที่จะตีกลับได้" });
            return Ok(new { message = "ส่งเรื่องตีกลับไปให้ Maker แก้ไขเรียบร้อย (สถานะเปลี่ยนเป็น Draft)" });
        }
    }
}