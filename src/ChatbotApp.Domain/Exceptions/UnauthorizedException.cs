namespace ChatbotApp.Domain.Exceptions;

public sealed class UnauthorizedException : DomainException
{
    public UnauthorizedException(string message = "Unauthorized access.") : base(message) { }
}

public sealed class ForbiddenAccessException : DomainException
{
    public ForbiddenAccessException(string message = "Access to the requested resource is forbidden.") : base(message) { }
}
