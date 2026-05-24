namespace ChatbotApp.Domain.Exceptions;

public sealed class ValidationException : DomainException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException()
        : base("One or more validation failures have occurred.")
    {
        Errors = new Dictionary<string, string[]>();
    }

    public ValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation failures have occurred.")
    {
        Errors = new Dictionary<string, string[]>(errors);
    }

    public ValidationException(string property, string error)
        : base("One or more validation failures have occurred.")
    {
        Errors = new Dictionary<string, string[]> { { property, new[] { error } } };
    }
}
