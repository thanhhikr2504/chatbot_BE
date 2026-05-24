using System.Text.Json;
using ChatbotApp.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using ValidationException = ChatbotApp.Domain.Exceptions.ValidationException;

namespace ChatbotApp.API.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var (status, title, detail, type) = ex switch
        {
            ValidationException ve =>
                (StatusCodes.Status400BadRequest,
                 "Validation failed",
                 "One or more validation errors occurred.",
                 "https://tools.ietf.org/html/rfc7231#section-6.5.1"),

            NotFoundException nfe =>
                (StatusCodes.Status404NotFound,
                 "Resource not found",
                 nfe.Message,
                 "https://tools.ietf.org/html/rfc7231#section-6.5.4"),

            UnauthorizedException ue =>
                (StatusCodes.Status401Unauthorized,
                 "Unauthorized",
                 ue.Message,
                 "https://tools.ietf.org/html/rfc7235#section-3.1"),

            ForbiddenAccessException fe =>
                (StatusCodes.Status403Forbidden,
                 "Forbidden",
                 fe.Message,
                 "https://tools.ietf.org/html/rfc7231#section-6.5.3"),

            ClaudeApiException cae =>
                (cae.StatusCode ?? StatusCodes.Status502BadGateway,
                 "Claude API error",
                 cae.Message,
                 "https://docs.anthropic.com/en/api/errors"),

            OperationCanceledException =>
                (499, "Client closed request", "The request was canceled.", "about:blank"),

            _ => (StatusCodes.Status500InternalServerError,
                  "Server error",
                  "An unexpected error occurred.",
                  "https://tools.ietf.org/html/rfc7231#section-6.6.1")
        };

        if (status >= 500)
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
        else
            _logger.LogWarning(ex, "Handled exception ({Status}): {Message}", status, ex.Message);

        var problem = new ProblemDetails
        {
            Type = type,
            Title = title,
            Status = status,
            Detail = detail,
            Instance = context.Request.Path
        };

        if (ex is ValidationException validation)
            problem.Extensions["errors"] = validation.Errors;

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";

        var json = JsonSerializer.Serialize(problem, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        await context.Response.WriteAsync(json);
    }
}
