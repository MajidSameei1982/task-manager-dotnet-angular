using System.IdentityModel.Tokens.Jwt;
using TaskManager.Application.Auth;
using TaskManager.Application.Common;

namespace TaskManager.Tests;

public class AuthServiceTests
{
    [Fact]
    public async Task Register_creates_a_user_and_returns_a_token()
    {
        using var services = new TestServices();

        var response = await services.Auth.RegisterAsync(
            new RegisterRequest("Ada@Example.com", "Password1", "Ada Lovelace"),
            CancellationToken.None);

        Assert.Equal("ada@example.com", response.User.Email);
        Assert.Equal("Ada Lovelace", response.User.DisplayName);
        Assert.False(string.IsNullOrWhiteSpace(response.AccessToken));
        Assert.True(response.ExpiresAt > DateTime.UtcNow);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(response.AccessToken);
        Assert.Equal(response.User.Id.ToString(), jwt.Subject);
        Assert.Equal("ada@example.com", jwt.Claims.Single(claim => claim.Type == "email").Value);
    }

    [Fact]
    public async Task Register_rejects_a_duplicate_email_ignoring_case()
    {
        using var services = new TestServices();
        await services.Auth.RegisterAsync(new RegisterRequest("ada@example.com", "Password1", "Ada"), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            services.Auth.RegisterAsync(new RegisterRequest("Ada@Example.com", "Password1", "Ada Again"), CancellationToken.None));

        Assert.Equal(409, exception.StatusCode);
    }

    [Fact]
    public async Task Login_succeeds_with_the_registered_password()
    {
        using var services = new TestServices();
        await services.Auth.RegisterAsync(new RegisterRequest("ada@example.com", "Password1", "Ada"), CancellationToken.None);

        var response = await services.Auth.LoginAsync(new LoginRequest(" ADA@example.com ", "Password1"), CancellationToken.None);

        Assert.Equal("ada@example.com", response.User.Email);
        Assert.False(string.IsNullOrWhiteSpace(response.AccessToken));
    }

    [Fact]
    public async Task Login_rejects_an_unknown_email_and_a_wrong_password()
    {
        using var services = new TestServices();
        await services.Auth.RegisterAsync(new RegisterRequest("ada@example.com", "Password1", "Ada"), CancellationToken.None);

        var unknown = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            services.Auth.LoginAsync(new LoginRequest("missing@example.com", "Password1"), CancellationToken.None));
        var wrong = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            services.Auth.LoginAsync(new LoginRequest("ada@example.com", "Wrongpass1"), CancellationToken.None));

        Assert.Equal(unknown.Message, wrong.Message);
    }
}
