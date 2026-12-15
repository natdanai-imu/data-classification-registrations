using api.Models;

namespace api.Interfaces;

/// Service สำหรับจัดการ Permission Profiles (PBAC)
public interface IPermissionService
{
    /// Permission Profiles ทั้งหมด พร้อมจำนวนผู้ใช้ในแต่ละ profile
    Task<List<PermissionResponse>> GetAllAsync();

    /// ดู Profile เดียว ตาม Name
    Task<PermissionResponse?> GetByNameAsync(string name);

    /// สร้าง Profile ใหม่ (Deny-by-Default keys ทั้งหมดเป็น false)
    Task<Permission> CreateAsync(CreatePermissionRequest request);

    /// อัปเดต keys ของ Profile (merge)
    Task<PermissionResponse?> UpdateAsync(string name, UpdatePermissionRequest request);

    /// ลบ Profile (throw ถ้าเป็น System Permission หรือมี User ใช้งาน)
    Task<bool> DeleteAsync(string name);

    /// ช็คว่า user มี permission key หรือไม่ (ใช้ใน controller อื่นๆ)
    Task<bool> UserHasPermissionAsync(string permissionId, string key);
}
