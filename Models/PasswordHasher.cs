using System.Security.Cryptography;

namespace Models
{
    public static class PasswordHasher
    {
        public static (byte[] hash, byte[] salt) HashPassword(string plain)
        {
            var salt = RandomNumberGenerator.GetBytes(32);
            using var pbkdf2 = new Rfc2898DeriveBytes(plain, salt, 100_000, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(32);
            return (hash, salt);
        }
    }
}
