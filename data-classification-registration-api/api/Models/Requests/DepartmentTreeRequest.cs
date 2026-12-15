using System.ComponentModel.DataAnnotations;

namespace api.Models.Requests
{
    public class DepartmentTreeRequest
    {
        // criteria ว่างได้ ถ้าไม่ส่ง Level/Department จะคืนโครงสร้างแผนกทั้งหมด (ต้นไม้เต็ม)
        // ฝั่งฟอร์ม (Classification.tsx) เรียกโดยไม่ส่ง criteria เพื่อโหลด cascader ครบทุกชั้น
        public string? Level { get; set; }

        public string? Department { get; set; }
    }
}   