using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using api.Interfaces;

namespace api.Controllers
{
    public class UploadEvidenceFormDto
    {
        public string Id { get; set; } = null!;
        public string? DestructionMethod { get; set; }
        public string? UpdatedBy { get; set; }
        public List<IFormFile> Files { get; set; } = new();
    }

    public class EvidenceBase64Input
    {
        public string FileName { get; set; } = null!;
        public string ContentType { get; set; } = null!;
        public string Base64String { get; set; } = null!;
        public long FileSize { get; set; }
    }

    [ApiController]
    [Route("api/[controller]")]
    public class EvidenceController : ControllerBase
    {
        private readonly IDestructionService _destructionService;

        public EvidenceController(IDestructionService destructionService)
        {
            _destructionService = destructionService;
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

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp",
            ".pdf",
            ".doc", ".docx",
            ".xls", ".xlsx"
        };
        private const long MaxFileSizeBytes = 20 * 1024 * 1024; // 20 MB per file

        [HttpPost("upload")]
        [RequestSizeLimit(100 * 1024 * 1024)] // 100 MB total request limit
        public async Task<IActionResult> UploadEvidence([FromForm] UploadEvidenceFormDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Id))
                return BadRequest(new { status = "fail", message = "กรุณาระบุไอดีข้อมูล (id)" });

            if (request.Files == null || !request.Files.Any())
                return BadRequest(new { status = "fail", message = "กรุณาแนบไฟล์อย่างน้อย 1 ไฟล์" });

            foreach (var file in request.Files)
            {
                if (file.Length <= 0 || file.Length > MaxFileSizeBytes)
                {
                    return BadRequest(new
                    {
                        status = "fail",
                        message = $"ไฟล์ '{file.FileName}' มีขนาดไม่ถูกต้อง (รองรับสูงสุด 20 MB ต่อไฟล์)"
                    });
                }

                var ext = Path.GetExtension(file.FileName);
                if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
                {
                    return BadRequest(new
                    {
                        status = "fail",
                        message = $"ไม่รองรับนามสกุลไฟล์ '{ext}' (รองรับเฉพาะรูปภาพ, PDF, Word และ Excel)"
                    });
                }
            }

            string uBy = !string.IsNullOrWhiteSpace(request.UpdatedBy) ? request.UpdatedBy.Trim() : GetCurrentUsername();

            var evidenceBase64List = new List<EvidenceBase64Input>();
            foreach (var file in request.Files)
            {
                using var memoryStream = new MemoryStream();
                await file.CopyToAsync(memoryStream);
                var fileBytes = memoryStream.ToArray();

                evidenceBase64List.Add(new EvidenceBase64Input
                {
                    FileName = file.FileName,
                    ContentType = file.ContentType,
                    Base64String = Convert.ToBase64String(fileBytes),
                    FileSize = file.Length
                });
            }

            var isDbUpdated = await _destructionService.UploadDestructionEvidenceAsync(request.Id, evidenceBase64List, uBy, request.DestructionMethod);

            if (!isDbUpdated)
            {
                return BadRequest(new { status = "fail", message = "ไม่พบข้อมูลไอดีใบงานนี้ในฐานข้อมูล หรือสถานะปัจจุบันไม่ถูกต้องตามเงื่อนไข (ต้องเป็น DS05, DS03 หรือ DS04)" });
            }

            return Ok(new
            {
                status = "success",
                message = $"อัปโหลดหลักฐานสำเร็จ {request.Files.Count} ไฟล์",
                fileCount = request.Files.Count,
                fileNames = request.Files.Select(f => f.FileName).ToList()
            });
        }

        [HttpGet("list/{destructionId}")]
        public async Task<IActionResult> GetEvidenceList(string destructionId)
        {
            if (string.IsNullOrEmpty(destructionId))
                return BadRequest(new { status = "fail", message = "กรุณาระบุ destructionId" });

            var evidences = await _destructionService.GetEvidenceListByDestructionIdAsync(destructionId);

            return Ok(new
            {
                status = "success",
                destructionId,
                fileCount = evidences.Count,
                files = evidences.Select(e => new
                {
                    id = e.Id,
                    fileName = e.FileName,
                    mimeType = e.MimeType, 
                    fileSize = e.FileSize,
                    uploadedBy = e.UploadedBy,
                    createdAt = e.CreatedAt,
                    base64Content = e.FileData != null ? Convert.ToBase64String(e.FileData) : null 
                })
            });
        }
    }
}