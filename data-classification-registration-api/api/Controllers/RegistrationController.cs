using Microsoft.AspNetCore.Mvc;
using api.Interfaces;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using api.Models;
using api.Services;
using Microsoft.Extensions.Logging;

namespace api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RegistrationController : ControllerBase
    {
        private readonly IRegistrationService _registrationService;
        private readonly IMasterService _masterService;
        private readonly IAuditLogService _auditLogService;
        private readonly ILogger<RegistrationController> _logger;
        public RegistrationController(IRegistrationService registrationService, IMasterService masterService, IAuditLogService auditLogService, ILogger<RegistrationController> logger)
        {
            _registrationService = registrationService;
            _masterService = masterService;
            _auditLogService = auditLogService;
            _logger = logger;
        }
        private string GetCurrentUsername(string fallback = "System")
        {
            return User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.UniqueName)?.Value
                ?? User.FindFirst("username")?.Value
                ?? User.FindFirst("preferred_username")?.Value
                ?? User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
                ?? User.Identity?.Name
                ?? fallback;
        }

        private string GetCurrentFullName(string fallback = "System")
        {
            return User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
                ?? User.FindFirst("fullName")?.Value
                ?? User.FindFirst("name")?.Value
                ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.UniqueName)?.Value
                ?? User.FindFirst("username")?.Value
                ?? fallback;
        }

        private string GetCurrentDepartment(string fallback = "GEN")
        {
            return User.FindFirst("departmentCode")?.Value
                ?? User.FindFirst("department")?.Value
                ?? User.FindFirst("Department")?.Value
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

            var dept = GetCurrentDepartment();
            return string.IsNullOrWhiteSpace(dept) || dept == "GEN" ? null : dept;
        }

        private string GetCurrentUserRole(string fallback = "Approver")
        {
            return User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
                ?? User.FindFirst("role")?.Value
                ?? User.FindFirst("Role")?.Value
                ?? fallback;
        }

        public class ActionRequestDto
        {
            public string? Remark { get; set; }
        }

        [HttpPost("RegisterData")]
        public async Task<IActionResult> RegisterData([FromBody] DataRegistrationDtos input)
        {
            if (input == null)
            {
                return BadRequest(new { message = "ข้อมูลส่งเข้ามาไม่ถูกต้องหรือเป็นค่าว่าง" });
            }

            try
            {
                var currentUsername = GetCurrentUsername();
                var currentFullName = GetCurrentFullName();
                var currentDepartment = GetCurrentDepartment();

                if (string.IsNullOrWhiteSpace(input.LoginName))
                {
                    input.LoginName = currentFullName;
                }
                if (string.IsNullOrWhiteSpace(input.MakerCode))
                {
                    input.MakerCode = !string.IsNullOrWhiteSpace(input.LoginName) ? input.LoginName : currentUsername;
                }
                if (string.IsNullOrWhiteSpace(input.DepartMent)) 
                {
                    input.DepartMent = currentDepartment;
                }
                if (string.IsNullOrWhiteSpace(input.CheckerName))
                {
                    input.CheckerName = "-";
                }
                if (string.IsNullOrWhiteSpace(input.BuHeadName))
                {
                    input.BuHeadName = "-";
                }
                var result = await _registrationService.SaveFormRegistration(input);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"เกิดข้อผิดพลาดภายในระบบ: {ex.Message}" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetPagedRegistrations([FromQuery] QueryParameters query)
        {
            try
            {
                // Department-Scoped: กรองตามแผนกผู้ใช้ (ยกเว้น SuperAdmin/BUHead)
                var scoped = GetScopedDepartment();
                if (scoped != null && string.IsNullOrWhiteSpace(query.departMent))
                    query.departMent = scoped;

                var result = _registrationService.SearchRegistrations(query);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { status = "error", message = $"เกิดข้อผิดพลาด: {ex.Message}" });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById([FromRoute] string id)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    return BadRequest(new { status = "fail", message = "กรุณาระบุ ID ที่ต้องการค้นหา" });
                }

                var registrationDetail = _registrationService.GetRegistrationById(id.Trim());

                if (registrationDetail == null)
                {
                    return NotFound(new { status = "fail", message = $"ไม่พบข้อมูลทะเบียนรหัส {id} ในระบบ" });
                }

                var historyLogs = await _registrationService.GetRegistrationHistoryAsync(id.Trim());

                return Ok(new
                {
                    status = "success",
                    data = registrationDetail,
                    history = historyLogs
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[GetById Error]: {ex.Message}");
                return StatusCode(500, new { status = "error", message = "เกิดข้อผิดพลาดในการดึงรายละเอียดข้อมูล" });
            }
        }

        [HttpPost("excel-import")]
        [DisableRequestSizeLimit]
        [RequestFormLimits(MultipartBodyLengthLimit = 200 * 1024 * 1024)]
        public async Task<IActionResult> ProcessExcelImport(Microsoft.AspNetCore.Http.IFormFile file, [FromForm] string? owner)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { status = "error", message = "กรุณาแนบไฟล์ Excel (.xlsx) สำหรับนำเข้าข้อมูล" });
            }

            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension != ".xlsx" && extension != ".xls")
            {
                return BadRequest(new { status = "error", message = "เส้น API นี้รองรับเฉพาะไฟล์ Excel เท่านั้น หากต้องการนำเข้าไฟล์ประเภทอื่น กรุณาใช้เส้น bulk-import" });
            }

            try
            {
                string resolvedOwner = !string.IsNullOrWhiteSpace(owner) ? owner.Trim() : GetCurrentUsername();
                var result = await _registrationService.ExecuteExcelImport(file, resolvedOwner);
                return Ok(new { status = "success", message = "นำเข้าไฟล์ Excel สำเร็จ", data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { status = "error", message = $"เกิดข้อผิดพลาดในการประมวลผลไฟล์ Excel: {ex.Message}" });
            }
        }

        [HttpPost("bulk-import")]
        [DisableRequestSizeLimit]
        [RequestFormLimits(MultipartBodyLengthLimit = 200 * 1024 * 1024)]
        public async Task<IActionResult> ProcessBulkImport(Microsoft.AspNetCore.Http.IFormFile file, [FromForm] string? owner)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("กรุณาแนบข้อมูลไฟล์สำหรับนำเข้าข้อมูล");
            }

            try
            {
                string resolvedOwner = !string.IsNullOrWhiteSpace(owner) ? owner.Trim() : GetCurrentUsername();
                var result = await _registrationService.ExecuteExcelImport(file, resolvedOwner);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"เกิดข้อผิดพลาดในการอ่านไฟล์: {ex.Message}");
            }
        }

        [HttpGet("export-excel")]
        public async Task<IActionResult> ExportToExcel()
        {
            var fileBytes = _registrationService.GenerateExcelReport();
            string fileName = $"Data_Classification_Report_{DateTime.UtcNow:yyyyMMdd}.xlsx";

            await _auditLogService.LogActivityAsync(
                fileName, "", fileName,
                "System", "Export Report",
                "Registration", "Success",
                $"ส่งออกรายงาน Excel: {fileName}",
                department: "ALL"
            );

            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        [HttpPost("EditSaveDataClass/{id}")]
        public async Task<IActionResult> EditSaveDataClass(string id, [FromBody] DataRegistrationUpdateDto input)
        {
            if (string.IsNullOrEmpty(id))
                return BadRequest(new { status = "error", message = "กรุณาระบุ ID" });

            if (input == null)
                return BadRequest(new { status = "error", message = "กรุณาส่งข้อมูลที่ต้องการแก้ไข" });

            input.Id = id.Trim();

            try
            {
                var currentUser = GetCurrentFullName();

                input.LoginName = !string.IsNullOrWhiteSpace(input.LoginName) && input.LoginName != "Unknown"
                                    ? input.LoginName
                                    : (!string.IsNullOrEmpty(currentUser) ? currentUser : "System");

                var isUpdated = await _registrationService.UpdateData(input);
                if (!isUpdated)
                    return NotFound(new { status = "error", message = "ไม่พบข้อมูลที่ต้องการแก้ไขในระบบ" });

                return Ok(new { status = "ok", message = "บันทึกและแก้ไขข้อมูลเรียบร้อยแล้ว" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in EditSaveDataClass");
                return StatusCode(500, new { status = "error", message = "เกิดข้อผิดพลาดภายในระบบ กรุณาลองใหม่อีกครั้ง" });
            }
        }

        [HttpPost("DeleteDataClassById/{id}")]
        public async Task<IActionResult> DeleteDataClassById(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return BadRequest(new { status = "error", message = "กรุณาระบุ ID ที่ต้องการลบ" });
            }

            try
            {
                var isDeleted = await _registrationService.DeleteData(id);

                if (!isDeleted)
                {
                    return NotFound(new { status = "error", message = $"ไม่พบรายการข้อมูล ID: {id} ในระบบ" });
                }
                return Ok(new { status = "ok", message = "ลบข้อมูล DataClass เรียบร้อยแล้ว" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in DeleteDataClassById");
                return StatusCode(500, new { status = "error", message = "เกิดข้อผิดพลาดภายในระบบ กรุณาลองใหม่อีกครั้ง" });
            }
        }

        [HttpPost("submit/{id}")]
        public async Task<IActionResult> SubmitRegistration(string id, [FromQuery] string makerName)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest(new { status = "error", message = "กรุณาระบุ ID" });

            var isSubmitted = await _registrationService.SubmitToChecker(id, makerName);

            if (!isSubmitted)
            {
                return NotFound(new { status = "error", message = "ไม่พบข้อมูล หรือเอกสารนี้ไม่อยู่ในสถานะที่จะส่งตรวจได้ (ต้องเป็น draft หรือ rejected เท่านั้น)" });
            }

            return Ok(new { status = "ok", message = "Submit registration successfully" });
        }

        [HttpPost("CloneDataMultiple")]
        public async Task<IActionResult> CloneDataMultiple([FromBody] CloneRequestDto request)
        {
            if (request == null || request.SelectedIds == null || !request.SelectedIds.Any())
            {
                return BadRequest(new { status = "error", message = "กรุณาระบุ ID ต้นฉบับที่ต้องการคัดลอกอย่างน้อย 1 รายการ" });
            }

            int inputYear = request.TargetYear;
            int targetYearCE = inputYear;
            
            if (inputYear >= 2500)
            {
                targetYearCE = inputYear - 543;
            }
            else if (inputYear > 2100 && inputYear < 2500)
            {
                return BadRequest(new { status = "error", message = "รูปแบบปีไม่ถูกต้อง" });
            }

            int currentYearCE = DateTime.UtcNow.Year;
            int maxAllowedYearCE = currentYearCE + 1;

            if (targetYearCE < 2000 || targetYearCE > maxAllowedYearCE)
            {
                int maxAllowedYearBE = maxAllowedYearCE + 543;
                return BadRequest(new
                {
                    status = "error",
                    message = $"กรุณาระบุปีให้ถูกต้อง (รองรับตั้งแต่ ค.ศ. 2000 - {maxAllowedYearCE} หรือ พ.ศ. 2543 - {maxAllowedYearBE} เท่านั้น)"
                });
            }

            try
            {
                string currentUser = GetCurrentUsername();

                int clonedCount = await _registrationService.CloneDataMultipleAsync(request.SelectedIds, targetYearCE, currentUser);

                if (clonedCount == 0)
                {
                    return NotFound(new { status = "error", message = "ไม่พบรายการข้อมูลต้นฉบับในระบบ หรือไม่สามารถคัดลอกได้เลย" });
                }

                return Ok(new
                {
                    status = "success",
                    message = $"คัดลอกข้อมูลจำนวน {clonedCount} รายการไปยังปี {inputYear} สำเร็จเรียบร้อย",
                    clonedCount = clonedCount
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { status = "error", message = $"เกิดข้อผิดพลาดในการคัดลอกข้อมูล: {ex.Message}" });
            }
        }

        [HttpPost("SendToCheckerWithNotification/{id}")]
        public async Task<IActionResult> SendToCheckerWithNotification(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return BadRequest(new { status = "fail", message = "กรุณาระบุ ID ของเอกสารที่ต้องการส่งตรวจ" });
            }

            try
            {
                string result = await _registrationService.SendToCheckerAndNotiById(id, "System");

                if (result == "pass")
                {
                    return Ok(new { status = "pass", message = "ส่งข้อมูลตรวจสอบและส่งอีเมลแจ้งเตือนสำเร็จ" });
                }

                return BadRequest(new { status = "fail", message = "ดำเนินการล้มเหลว กรุณาตรวจสอบว่าเอกสารอยู่ในสถานะ Draft หรือ Rejected เท่านั้น" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in SendToCheckerWithNotification");
                return StatusCode(500, new { status = "fail", message = $"เกิดข้อผิดพลาดภายในระบบ: {ex.Message}" });
            }
        }

        [HttpPost("checker-approve/{id}")]
        public async Task<IActionResult> CheckerApproveRegistration(string id, [FromQuery] string? approverName)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest(new { status = "fail", message = "กรุณาระบุไอดีเอกสาร" });

            string resolvedApprover = !string.IsNullOrWhiteSpace(approverName) ? approverName.Trim() : GetCurrentFullName("System-Checker");
            var result = await _registrationService.CheckerApproveRegistration(id, resolvedApprover);
            if (!result)
                return BadRequest(new { status = "fail", message = "ไม่สามารถอนุมัติได้ กรุณาเช็กว่าสถานะเอกสารเป็น CK01 หรือไม่" });

            return Ok(new { status = "success", message = "Checker อนุมัติส่งต่อให้ BU Head เรียบร้อย" });
        }

        [HttpPost("buhead-approve/{id}")]
        public async Task<IActionResult> BuHeadApproveRegistration(string id, [FromQuery] string? approverName)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest(new { status = "fail", message = "กรุณาระบุไอดีเอกสาร" });

            string resolvedApprover = !string.IsNullOrWhiteSpace(approverName) ? approverName.Trim() : GetCurrentFullName("System-BUHead");
            var result = await _registrationService.BuHeadApproveRegistration(id, resolvedApprover);
            if (!result)
                return BadRequest(new { status = "fail", message = "ไม่สามารถอนุมัติได้ กรุณาเช็กว่าสถานะเอกสารเป็น BU01 หรือไม่" });

            return Ok(new { status = "success", message = "BU Head อนุมัติรับเอกสารเข้าคลังเสร็จสมบูรณ์" });
        }

        [HttpPost("checker-return/{id}")]
        public async Task<IActionResult> CheckerReturn(string id, [FromBody] ActionRequestDto request)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest(new { status = "error", message = "กรุณาระบุ ID ข้อมูล" });

            try
            {
                string actionBy = GetCurrentFullName("System-Checker");
                string remark = request?.Remark ?? "";
                var result = await _registrationService.ProcessWorkflowActionAsync(id, "CheckerReturn", remark, actionBy);
                return Ok(new { status = "success", message = "ส่งกลับข้อมูลให้แก้ไขเรียบร้อยแล้ว", data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { status = "error", message = $"เกิดข้อผิดพลาด: {ex.Message}" });
            }
        }

        [HttpPost("checker-reject/{id}")]
        public async Task<IActionResult> CheckerReject(string id, [FromBody] ActionRequestDto request)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest(new { status = "error", message = "กรุณาระบุ ID ข้อมูล" });

            try
            {
                string actionBy = GetCurrentFullName("System-Checker");
                string remark = request?.Remark ?? "";
                var result = await _registrationService.ProcessWorkflowActionAsync(id, "CheckerReject", remark, actionBy);
                return Ok(new { status = "success", message = "ปฏิเสธข้อมูลโดย Checker เรียบร้อยแล้ว", data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { status = "error", message = $"เกิดข้อผิดพลาด: {ex.Message}" });
            }
        }

        [HttpPost("buhead-return/{id}")]
        public async Task<IActionResult> BuHeadReturn(string id, [FromBody] ActionRequestDto request)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest(new { status = "error", message = "กรุณาระบุ ID ข้อมูล" });

            try
            {
                string actionBy = GetCurrentFullName("System-BUHead");
                string remark = request?.Remark ?? "";
                var result = await _registrationService.ProcessWorkflowActionAsync(id, "BuHeadReturn", remark, actionBy);
                return Ok(new { status = "success", message = "ส่งกลับข้อมูลให้แก้ไขโดย BU Head เรียบร้อยแล้ว", data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { status = "error", message = $"เกิดข้อผิดพลาด: {ex.Message}" });
            }
        }

        [HttpPost("buhead-reject/{id}")]
        public async Task<IActionResult> BuHeadReject(string id, [FromBody] ActionRequestDto request)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest(new { status = "error", message = "กรุณาระบุ ID ข้อมูล" });

            try
            {
                string actionBy = GetCurrentFullName("System-BUHead");
                string remark = request?.Remark ?? "";
                var result = await _registrationService.ProcessWorkflowActionAsync(id, "BuHeadReject", remark, actionBy);
                return Ok(new { status = "success", message = "ปฏิเสธข้อมูลโดย BU Head เรียบร้อยแล้ว", data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { status = "error", message = $"เกิดข้อผิดพลาด: {ex.Message}" });
            }
        }

        [HttpPost("review-action/{id}")]
        public async Task<IActionResult> ReviewRegistrationAction(string id, [FromQuery] string? actorName, [FromQuery] string? role, [FromQuery] string action, [FromQuery] string? remark)
        {
            bool result;
            string resolvedActor = !string.IsNullOrWhiteSpace(actorName) ? actorName.Trim() : GetCurrentFullName();
            string resolvedRole = !string.IsNullOrWhiteSpace(role) ? role.Trim() : (User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "Approver");

            if (action.Equals("Return", StringComparison.OrdinalIgnoreCase))
            {
                result = await _registrationService.ReturnToMaker(id, resolvedActor, resolvedRole, remark ?? "");
            }
            else if (action.Equals("Reject", StringComparison.OrdinalIgnoreCase))
            {
                result = await _registrationService.RejectRegistration(id, resolvedActor, resolvedRole, remark ?? "");
            }
            else
            {
                return BadRequest(new { status = "fail", message = "Action ไม่ถูกต้อง (ต้องเป็น Return หรือ Reject เท่านั้น)" });
            }

            if (!result)
                return BadRequest(new { status = "fail", message = "ดำเนินการไม่สำเร็จ กรุณาตรวจสอบสถานะของเอกสารหรือสิทธิ์ของผู้ใช้งาน" });

            return Ok(new { status = "success", message = $"ดำเนินการบันทึกผลการ {action} ฝั่งลงทะเบียนเสร็จเรียบร้อย" });
        }

        [HttpGet("view-inbox")]
        [ProducesResponseType(typeof(List<DataClassInfo>), 200)]
        public IActionResult ViewInbox([FromQuery] string? checkCode, [FromQuery] string? buHeadCode, [FromQuery] string? status)
        {
            try
            {
                List<DataClassInfo> inboxList = _registrationService.GetViewInbox(checkCode, buHeadCode, status);

                return Ok(inboxList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[ViewInbox Error]: {ex.Message}");
                return StatusCode(500, "เกิดข้อผิดพลาดภายในระบบในการดึงข้อมูล Inbox");
            }
        }
        [HttpGet("view-info/{dataClassId}")]
        [ProducesResponseType(typeof(DataClassInfo), 200)]
        public IActionResult ViewInfoByDataClassId([FromRoute] string dataClassId)
        {
            try
            {
                var dataInfo = _registrationService.GetByDataClassId(dataClassId);

                if (dataInfo == null)
                {
                    return NotFound($"ไม่พบข้อมูลคลาสไอดี {dataClassId} ในระบบ");
                }
                return Ok(dataInfo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[ViewInfoByDataClassId Error]: {ex.Message}");
                return StatusCode(500, "เกิดข้อผิดพลาดภายในระบบในการดึงรายละเอียดข้อมูล");
            }
        }

        [HttpGet("template-excel-download")]
        public async Task<IActionResult> DownloadExcelTemplate()
        {
            string filePath = Path.Combine(AppContext.BaseDirectory, "Templates", "TemplateExcel.xlsx");

            // เช้คว่ามีไฟล์จริงมั้ย
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("ไม่พบไฟล์ Template กรุณาตรวจสอบการตั้งค่าโฟลเดอร์");
            }

            // อ่านไฟล์ออกมาเป็น Byte Array
            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);

            // แปลง Byte Array เป็น Base String
            string base64String = Convert.ToBase64String(fileBytes);

            string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            string downloadName = "TemplateExcel.xlsx";

            // ส่งข้อมูลกลับไปแบบ JSON พร้อม Base String ให้หน้าบ้าน
            return Ok(new
            {
                fileName = downloadName,
                contentType = contentType,
                base64Data = base64String
            });
        }

    }
}