namespace EventManager.Application.Services.Interfaces;

public interface IPasswordHashService
{
    string GetPasswordHash(string password);

    bool VerifyPassword(string password, string passwordHash);
}
