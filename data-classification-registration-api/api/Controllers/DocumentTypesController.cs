using Microsoft.AspNetCore.Mvc;
using api.Models;
using api.Interfaces;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DocumentTypesController : ControllerBase
    {
        private readonly IDocumentTypeService _documentTypeService;
        private readonly ILogger<DocumentTypesController> _logger;

        public DocumentTypesController(IDocumentTypeService documentTypeService, ILogger<DocumentTypesController> logger)
        {
            _documentTypeService = documentTypeService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> CreateDocumentType([FromBody] DocumentType input)
        {
            if (input == null || string.IsNullOrEmpty(input.DocumentTypeCode) || string.IsNullOrEmpty(input.DocumentTypeName))
            {
                return BadRequest("ข้อมูลไม่ถูกต้อง กรุณาระบุรหัสและชื่อประเภทเอกสารให้ครบถ้วน");
            }

            try
            {
                var result = await _documentTypeService.Create(input);
                return Ok(new { message = "บันทึกข้อมูลประเภทเอกสารสำเร็จ", data = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CreateDocumentType");
                return StatusCode(500, $"เกิดข้อผิดพลาดภายในระบบ: {ex.Message}");
            }
        }

        [HttpGet]
        public IActionResult GetAllDocumentTypes(
            [FromQuery] string? keyword,
            [FromQuery] string? status,
            [FromQuery] int? pageNumber,
            [FromQuery] int? pageSize)
        {
            try
            {
                var result = _documentTypeService.GetAll(keyword, status, pageNumber, pageSize);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetAllDocumentTypes");
                return StatusCode(500, $"เกิดข้อผิดพลาดในการดึงข้อมูล: {ex.Message}");
            }
        }

        [HttpGet("{id}")]
        public IActionResult GetDocumentTypeById(string id)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest("โปรดระบุ ID");

            var result = _documentTypeService.GetById(id);
            if (result == null) return NotFound($"ไม่พบข้อมูลประเภทเอกสาร ID: {id}");

            return Ok(result);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDocumentType(string id, [FromBody] DocumentType input)
        {
            if (string.IsNullOrEmpty(id) || input == null) return BadRequest("ข้อมูลไม่ถูกต้อง");

            try
            {
                var isUpdated = await _documentTypeService.Update(id, input);
                if (!isUpdated) return NotFound("ไม่พบรายการประเภทเอกสารที่ต้องการแก้ไข");

                return Ok(new { message = "แก้ไขข้อมูลประเภทเอกสารเรียบร้อยแล้ว" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in UpdateDocumentType");
                return StatusCode(500, $"เกิดข้อผิดพลาดในการแก้ไขข้อมูล: {ex.Message}");
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDocumentType(string id)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest("โปรดระบุ ID");

            try
            {
                var isDeleted = await _documentTypeService.Delete(id);
                if (!isDeleted) return NotFound("ไม่พบรายการประเภทเอกสารที่ต้องการลบ");

                return Ok(new { message = "ลบรายการประเภทเอกสารสำเร็จ" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in DeleteDocumentType");
                return StatusCode(500, $"เกิดข้อผิดพลาดในการลบข้อมูล: {ex.Message}");
            }
        }
    }
}