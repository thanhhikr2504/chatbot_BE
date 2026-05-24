namespace ChatbotApp.Domain.Exceptions;

public sealed class ClaudeApiException : DomainException
{
    public int? StatusCode { get; }
    public string? ErrorType { get; }

    public ClaudeApiException(string message, int? statusCode = null, string? errorType = null)
        : base(message)
    {
        StatusCode = statusCode;
        ErrorType = errorType;
    }

    public ClaudeApiException(string message, Exception inner, int? statusCode = null)
        : base(message, inner)
    {
        StatusCode = statusCode;
    }
}
