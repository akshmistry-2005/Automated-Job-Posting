using Microsoft.AspNetCore.Identity;
using Platform.Application.Common.Interfaces;

namespace Platform.Infrastructure.Security;

public sealed class PasswordHashService : IPasswordHashService
{
    private static readonly object DummyUser = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string HashPassword(string password) =>
        _hasher.HashPassword(DummyUser, password);

    public bool VerifyPassword(string passwordHash, string providedPassword) =>
        _hasher.VerifyHashedPassword(DummyUser, passwordHash, providedPassword)
            is PasswordVerificationResult.Success
            or PasswordVerificationResult.SuccessRehashNeeded;
}
