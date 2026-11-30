using TaskManager.Application.Abstractions;
using TaskManager.Application.Common;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Auth;

public sealed class AuthService(IUserRepository users, IPasswordHasher passwords, IJwtTokenGenerator tokens)
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        if (await users.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var user = new User
        {
            Email = email,
            DisplayName = request.DisplayName.Trim(),
            PasswordHash = passwords.Hash(request.Password),
            CreatedAt = DateTime.UtcNow
        };

        await users.AddAsync(user, cancellationToken);
        await users.SaveChangesAsync(cancellationToken);
        return Issue(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var user = await users.FindByEmailAsync(email, cancellationToken);
        if (user is null || !passwords.Verify(user.PasswordHash, request.Password))
        {
            throw new UnauthorizedAppException("Email or password is incorrect.");
        }

        return Issue(user);
    }

    public async Task<UserProfile> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken)
            ?? throw new UnauthorizedAppException("Account was not found.");

        return ToProfile(user);
    }

    private AuthResponse Issue(User user)
    {
        var accessToken = tokens.CreateToken(user);
        return new AuthResponse(accessToken.Token, accessToken.ExpiresAt, ToProfile(user));
    }

    private static UserProfile ToProfile(User user) => new(user.Id, user.Email, user.DisplayName);

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
