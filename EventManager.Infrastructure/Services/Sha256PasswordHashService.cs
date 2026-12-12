using EventManager.Application.Services.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace EventManager.Infrastructure.Services;

public class Sha256PasswordHashService : IPasswordHashService
{
    public string GetPasswordHash(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));

        return Convert.ToHexString(bytes);
    }

    public bool VerifyPassword(string password, string passwordHash)
    {
        return GetPasswordHash(password) == passwordHash;
    }
}
