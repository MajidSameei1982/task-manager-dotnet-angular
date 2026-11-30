namespace TaskManager.Infrastructure.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "Meridian";

    public string Audience { get; set; } = "Meridian";

    public string Key { get; set; } = string.Empty;

    public int ExpiresMinutes { get; set; } = 480;
}
