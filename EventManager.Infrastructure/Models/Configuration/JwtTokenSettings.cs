namespace EventManager.Infrastructure.Models.Configuration;

public class JwtTokenSettings
{
    public const string SectionName = "Auth:JwtToken";

    public required string SecretKey { get; init; }
    public required string SecurityAlgorithm { get; init; }
    public required string Issuer { get; init; }
    public required string Audience { get; init; }
    public required int ExpiresInMinutes { get; init; }
    public required int ClockSkewInMinutes { get; init; }
}
