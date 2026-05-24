namespace ChatbotApp.Infrastructure.Configuration;

public sealed class ClaudeApiOptions
{
    public const string SectionName = "ClaudeApi";

    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "claude-sonnet-4-20250514";
    public int MaxTokens { get; set; } = 1024;
    public double Temperature { get; set; } = 0.7;
    public string BaseUrl { get; set; } = "https://api.anthropic.com";
    public string AnthropicVersion { get; set; } = "2023-06-01";
    public int TimeoutSeconds { get; set; } = 120;
}
