namespace Platform.Application.Common.Interfaces;

public interface IPasswordHashService
{
    string HashPassword(string password);
    bool VerifyPassword(string passwordHash, string providedPassword);
}
