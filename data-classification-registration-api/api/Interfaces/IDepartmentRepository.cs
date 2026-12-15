using api.Models.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace api.Interfaces
{
    public interface IDepartmentRepository
    {
        // พิมพ์เขียวสำหรับดึงข้อมูลแผนกทั้งหมดที่ยังเปิดใช้งานอยู่
        // criteria ว่างได้: ถ้าไม่ส่ง level/department จะคืน active ทั้งหมด (ใช้โหลดต้นไม้เต็ม)
        Task<List<DepartmentDropdown>> GetAllActiveDepartmentsAsync(string? level, string? department);
        Task<List<DepartmentDropdown>> GetActiveDepartmentsByCriteriaAsync(string? level, string? department);
    }
}