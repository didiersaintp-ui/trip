using BuildingBlocks.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Text.Json;

namespace BuildingBlocks.Common.Middleware;

/// <summary>
/// Global exception handler that catches all unhandled exceptions
/// and returns standardized RFC 7807 Problem Details responses
/// </summary>
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        var userId = httpContext.User?.Identity?.Name;

        // Log the exception with full context
        LogException(exception, traceId, userId, httpContext.Request.Path);

        var problemDetails = CreateProblemDetails(exception, traceId, httpContext);

        httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/problem+json";

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = _environment.IsDevelopment()
        };

        await httpContext.Response.WriteAsJsonAsync(problemDetails, options, cancellationToken);

        return true;
    }

    private ProblemDetails CreateProblemDetails(Exception exception, string traceId, HttpContext context)
    {
        return exception switch
        {
            ValidationException validationEx => new ValidationProblemDetails(validationEx.Errors)
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                Title = "Validation Error",
                Status = StatusCodes.Status400BadRequest,
                Detail = validationEx.Message,
                Instance = context.Request.Path,
                Extensions =
                {
                    ["traceId"] = traceId,
                    ["code"] = validationEx.Code
                }
            },

            NotFoundException notFoundEx => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.4",
                Title = "Resource Not Found",
                Status = StatusCodes.Status404NotFound,
                Detail = notFoundEx.Message,
                Instance = context.Request.Path,
                Extensions =
                {
                    ["traceId"] = traceId,
                    ["code"] = notFoundEx.Code,
                    ["entityName"] = notFoundEx.EntityName,
                    ["entityId"] = notFoundEx.EntityId.ToString()
                }
            },

            ConflictException conflictEx => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.8",
                Title = "Conflict",
                Status = StatusCodes.Status409Conflict,
                Detail = conflictEx.Message,
                Instance = context.Request.Path,
                Extensions =
                {
                    ["traceId"] = traceId,
                    ["code"] = conflictEx.Code
                }
            },

            UnauthorizedException unauthorizedEx => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7235#section-3.1",
                Title = "Unauthorized",
                Status = StatusCodes.Status401Unauthorized,
                Detail = unauthorizedEx.Message,
                Instance = context.Request.Path,
                Extensions =
                {
                    ["traceId"] = traceId,
                    ["code"] = unauthorizedEx.Code
                }
            },

            BusinessRuleException businessEx => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                Title = "Business Rule Violation",
                Status = StatusCodes.Status400BadRequest,
                Detail = businessEx.Message,
                Instance = context.Request.Path,
                Extensions =
                {
                    ["traceId"] = traceId,
                    ["code"] = businessEx.Code
                }
            },

            DomainException domainEx => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                Title = "Domain Error",
                Status = StatusCodes.Status400BadRequest,
                Detail = domainEx.Message,
                Instance = context.Request.Path,
                Extensions =
                {
                    ["traceId"] = traceId,
                    ["code"] = domainEx.Code,
                    ["metadata"] = domainEx.Metadata
                }
            },

            _ => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1",
                Title = "Internal Server Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = _environment.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred. Please try again later.",
                Instance = context.Request.Path,
                Extensions =
                {
                    ["traceId"] = traceId
                }
            }
        };
    }

    private void LogException(Exception exception, string traceId, string? userId, string path)
    {
        var logLevel = exception switch
        {
            ValidationException => LogLevel.Warning,
            NotFoundException => LogLevel.Warning,
            BusinessRuleException => LogLevel.Warning,
            DomainException => LogLevel.Warning,
            _ => LogLevel.Error
        };

        _logger.Log(
            logLevel,
            exception,
            "Exception occurred: {ExceptionType} | TraceId: {TraceId} | UserId: {UserId} | Path: {Path} | Message: {Message}",
            exception.GetType().Name,
            traceId,
            userId ?? "Anonymous",
            path,
            exception.Message);

        // Log additional context for specific exception types
        if (exception is ValidationException validationEx && validationEx.Errors.Any())
        {
            _logger.LogWarning(
                "Validation errors: {ValidationErrors}",
                JsonSerializer.Serialize(validationEx.Errors));
        }

        if (exception is NotFoundException notFoundEx)
        {
            _logger.LogWarning(
                "Entity not found: {EntityName} with ID {EntityId}",
                notFoundEx.EntityName,
                notFoundEx.EntityId);
        }
    }
}
