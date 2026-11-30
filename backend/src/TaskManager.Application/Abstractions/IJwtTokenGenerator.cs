using TaskManager.Domain.Entities;

namespace TaskManager.Application.Abstractions;

public sealed record AccessToken(string Token, DateTime ExpiresAt);

public interface IJwtTokenGenerator
{
    AccessToken CreateToken(User user);
}
