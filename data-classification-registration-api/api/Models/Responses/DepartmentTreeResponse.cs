using System.Collections.Generic;

namespace api.Models.Responses
{
    public class DepartmentTreeResponse
    {
        public string? Id { get; set; }
        public string? DepartmentCode { get; set; }
        public string? DepartmentNameTh { get; set; }
        public string? Level { get; set; }
        public string? AssetPrefix { get; set; }
        
        // อาเรย์ลูกสำหรับทำ Cascading Dropdown
        public List<DepartmentTreeResponse> Children { get; set; } = new List<DepartmentTreeResponse>();
    }
}