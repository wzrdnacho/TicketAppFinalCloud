using System.Security.Cryptography;
using System.Text;

namespace TicketApp.Server.Security
{
    public static class PasswordHasher
    {
        public static string Hash(string input)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input.Trim()));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}