using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application.Common;

namespace TaskManager.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger,
    IHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            if (exception is AppException appException)
            {
                logger.LogWarning(
                    "Request {Method} {Path} failed with status {Status}: {Message}",
                    context.Request.Method,
                    context.Request.Path,
                    appException.StatusCode,
                    appException.Message);
            }
            else
            {
                logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            }

            if (context.Response.HasStarted)
            {
                throw;
            }

            await WriteProblem(context, exception);
        }
    }

    private async Task WriteProblem(HttpContext context, Exception exception)
    {
        if (exception is AppValidationException validation)
        {
            var problem = new ValidationProblemDetails(new Dictionary<string, string[]>(validation.Errors))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = "One or more fields are invalid.",
                Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(problem, JsonOptions, "application/problem+json");
            return;
        }

        var status = exception switch
        {
            NotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            UnauthorizedAppException => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError
        };

        var title = status switch
        {
            StatusCodes.Status404NotFound => "Not found",
            StatusCodes.Status409Conflict => "Conflict",
            StatusCodes.Status401Unauthorized => "Unauthorized",
            _ => "An unexpected error occurred."
        };

        var detail = status == StatusCodes.Status500InternalServerError && !environment.IsDevelopment()
            ? "An unexpected error occurred."
            : exception.Message;

        var details = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        details.Extensions["traceId"] = context.TraceIdentifier;
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(details, JsonOptions, "application/problem+json");
    }
}
