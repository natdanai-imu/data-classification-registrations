using System.Security.Cryptography;
using System.Text;

namespace api.Services;

/// Password hashing interface แยกจาก AuthService
/// </summary>
public interface IPasswordHasher
{
    (string Hash, string Salt) HashSecure(string password);
    bool VerifySecure(string password, string storedHash, string storedSalt);
    bool VerifyLegacy(string password, string storedHash, string username);
}

/// PBKDF-HMAC-SHA password hasher ()
/// - สร้าง/เปลี่ยนรหัสผ่านใหม่ทุกจุด ใช้ HashSecure (PBKDF-HMAC-SHA) เท่านั้น
/// - Legacy verify (VerifyLegacy) เก็บไว้แค่ login ของ user เก่า (read-path) ไม่มีการเขียน hash แบบ legacy
public sealed class PasswordHasher : IPasswordHasher
{
    private const int Iterations = 100_000;
    private const int SaltBytes = 32;
    private const int OutputBytes = 32;

    public (string Hash, string Salt) HashSecure(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, Iterations, HashAlgorithmName.SHA512, OutputBytes);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public bool VerifySecure(string password, string storedHash, string storedSalt)
    {
        try
        {
            var salt = Convert.FromBase64String(storedSalt);
            var expected = Convert.FromBase64String(storedHash);
            var actual = Rfc2898DeriveBytes.Pbkdf2(
                password, salt, Iterations, HashAlgorithmName.SHA512, OutputBytes);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch
        {
            return false;
        }
    }

    /// เก็บไว้เฉพาะ "อ่าน" ของ user เก่าที่ยังไม่ upgrade ห้ามมี path ไหนเรียก "เขียน" ด้วยฟังก์ชันนี้อีก
    public bool VerifyLegacy(string password, string storedHash, string username)
    {
        try
        {
            // รูปแบบ HMACSHA(username lowercase)
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(username.ToLowerInvariant()));
            var computed = Convert.ToBase64String(
                hmac.ComputeHash(Encoding.UTF8.GetBytes(password)));
            if (CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(computed), Encoding.UTF8.GetBytes(storedHash)))
                return true;
        }
        catch { /* fall through */ }

        // รูปแบบ "salt:hash" เก่า
        var parts = storedHash.Split(':', 2);
        if (parts.Length == 2)
        {
            try
            {
                using var hmac2 = new HMACSHA256(Convert.FromBase64String(parts[0]));
                var computed2 = Convert.ToBase64String(
                    hmac2.ComputeHash(Encoding.UTF8.GetBytes(password)));
                if (CryptographicOperations.FixedTimeEquals(
                        Encoding.UTF8.GetBytes(computed2), Encoding.UTF8.GetBytes(parts[1])))
                    return true;
            }
            catch { /* fall through */ }
        }

        // salt คงที่ "dcr" รองรับ record เก่ามาก ๆ
        try
        {
            using var hmac3 = new HMACSHA256(Encoding.UTF8.GetBytes("dcr"));
            var computed3 = Convert.ToBase64String(
                hmac3.ComputeHash(Encoding.UTF8.GetBytes(password)));
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computed3), Encoding.UTF8.GetBytes(storedHash));
        }
        catch
        {
            return false;
        }
    }
}
