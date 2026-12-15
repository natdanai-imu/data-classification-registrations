using Microsoft.AspNetCore.Mvc;
using api.Interfaces;
using System.Security.Claims;
using System.Threading.Tasks;

namespace api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;
        private readonly INotificationService _notificationService;

        public DashboardController(IDashboardService dashboardService, INotificationService notificationService)
        {
            _dashboardService = dashboardService;
            _notificationService = notificationService;
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetDashboardStats([FromQuery] int? year, [FromQuery] string? department)
        {
            string role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Admin"; 
            string userDept = User.FindFirst("departmentCode")?.Value 
                              ?? User.FindFirst("department")?.Value 
                              ?? User.FindFirst("Department")?.Value ?? "";

            var stats = await _dashboardService.GetDashboardDataAsync(role, userDept, year, department);
            return Ok(stats);
        }

        [HttpGet("classification-progress")]
        public async Task<IActionResult> GetClassificationProgress([FromQuery] int? year, [FromQuery] string? department)
        {
            string role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Admin";
            string userDept = User.FindFirst("departmentCode")?.Value 
                              ?? User.FindFirst("department")?.Value 
                              ?? User.FindFirst("Department")?.Value ?? "";

            var stats = await _dashboardService.GetDashboardDataAsync(role, userDept, year, department);
            return Ok(stats);
        }

        [HttpGet("destruction-progress")]
        public async Task<IActionResult> GetDestructionProgress([FromQuery] int? year, [FromQuery] string? department)
        {
            string role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Admin";
            string userDept = User.FindFirst("departmentCode")?.Value 
                              ?? User.FindFirst("department")?.Value 
                              ?? User.FindFirst("Department")?.Value ?? "";

            var stats = await _dashboardService.GetDashboardDataAsync(role, userDept, year, department);
            
            return Ok(stats);
        }

        [HttpGet("notifications")]
        public IActionResult GetMyNotifications([FromQuery] bool unreadOnly = false)
        {
            var username = User.Identity?.Name ?? "";
            var notifications = _notificationService.GetNotifications(username, unreadOnly);
            return Ok(new
            {
                total = notifications.Count,
                unreadCount = _notificationService.GetUnreadCount(username),
                notifications
            });
        }

        [HttpPost("notifications/mark-read/{id}")]
        public IActionResult MarkNotificationRead(string id)
        {
            var result = _notificationService.MarkAsRead(id);
            if (!result)
                return NotFound(new { message = "ไม่พบการแจ้งเตือนนี้" });
            return Ok(new { message = "ทำเครื่องหมายว่าอ่านแล้ว" });
        }

        [HttpGet("notifications/unread-count")]
        public IActionResult GetUnreadCount()
        {
            var username = User.Identity?.Name ?? "";
            var count = _notificationService.GetUnreadCount(username);
            return Ok(new { unreadCount = count });
        }
    }
}