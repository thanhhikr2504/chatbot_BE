namespace ChatbotApp.Infrastructure.Configuration;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "ChatbotApp";
    public string Audience { get; set; } = "ChatbotApp";
    public int ExpiryMinutes { get; set; } = 1440;
}
