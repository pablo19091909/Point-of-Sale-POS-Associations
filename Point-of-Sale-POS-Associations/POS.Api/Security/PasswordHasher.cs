using System.Security.Cryptography;
using System.Text;

namespace POS.Api.Security;

public static class PasswordHasher
{
    public static string Hash(string password)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
        return BitConverter.ToString(bytes).Replace("-", "").ToUpperInvariant();
    }
}
