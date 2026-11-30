using Microsoft.AspNetCore.Identity;
using TaskManager.Application.Abstractions;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Auth;

public sealed class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _inner = new();

    public string Hash(string password) => _inner.HashPassword(new User(), password);

    public bool Verify(string passwordHash, string password)
    {
        var result = _inner.VerifyHashedPassword(new User(), passwordHash, password);
        return result != PasswordVerificationResult.Failed;
    }
}
