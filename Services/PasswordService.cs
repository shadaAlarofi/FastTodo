using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using System.Text;

namespace FastTodo.Services
{
    /// <summary>
    /// تجزئة كلمات المرور بـ PBKDF2 مع Salt عشوائي (PasswordHasher المدمج في ASP.NET Core).
    /// يتعرف على تجزئة SHA-256 القديمة حتى تستمر الحسابات السابقة في العمل ثم تُرقّى عند أول دخول.
    /// </summary>
    public class PasswordService
    {
        /// <summary>قيمة لا تطابق أي كلمة مرور. يكتبها الـ migration للحسابات التي نُشرت كلماتها في الكود.</summary>
        public const string LockedHash = "LOCKED";

        private static readonly object Owner = new();
        private readonly PasswordHasher<object> _hasher = new();

        public string Hash(string password) => _hasher.HashPassword(Owner, password);

        public bool Verify(string storedHash, string? password, out bool needsUpgrade)
        {
            needsUpgrade = false;
            if (string.IsNullOrEmpty(password) || storedHash == LockedHash)
                return false;

            if (IsLegacy(storedHash))
            {
                needsUpgrade = CryptographicOperations.FixedTimeEquals(
                    SHA256.HashData(Encoding.UTF8.GetBytes(password)),
                    Convert.FromBase64String(storedHash));
                return needsUpgrade;
            }

            var result = _hasher.VerifyHashedPassword(Owner, storedHash, password);
            needsUpgrade = result == PasswordVerificationResult.SuccessRehashNeeded;
            return result != PasswordVerificationResult.Failed;
        }

        // تجزئة SHA-256 بترميز Base64 طولها 44 حرفًا دائمًا، أما PBKDF2 فطولها 84
        private static bool IsLegacy(string hash) => hash.Length == 44;
    }
}
