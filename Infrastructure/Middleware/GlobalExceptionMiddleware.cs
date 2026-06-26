using Cbrain.DTOs.Common;
using System.Text.Json;

namespace Cbrain.Infrastructure.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public GlobalExceptionMiddleware(RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger)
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
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex,
                "Business rule violation on {Method} {Path}",
                context.Request.Method, context.Request.Path);

            if (context.Response.HasStarted) throw;

            context.Response.StatusCode = 400;
            context.Response.ContentType = "application/json";

            var body = ApiResponse.Fail(ex.Message,
                new List<ApiError>
                {
                    new() { Code = "BAD_REQUEST", Description = ex.Message }
                });

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(body, JsonOptions));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex,
                "Validation error on {Method} {Path}",
                context.Request.Method, context.Request.Path);

            if (context.Response.HasStarted) throw;

            context.Response.StatusCode = 400;
            context.Response.ContentType = "application/json";

            var body = ApiResponse.Fail(ex.Message,
                new List<ApiError>
                {
                    new() { Code = "VALIDATION_ERROR", Description = ex.Message }
                });

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(body, JsonOptions));
        }
        catch (OperationCanceledException)
        {
            // Client disconnected
            _logger.LogDebug("Request cancelled: {Method} {Path}",
                context.Request.Method, context.Request.Path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Unhandled exception on {Method} {Path}",
                context.Request.Method, context.Request.Path);

            if (context.Response.HasStarted) throw;

            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";

            var body = ApiResponse.Fail("An unexpected error occurred.",
                new List<ApiError>
                {
                    new() { Code = "UNEXPECTED_ERROR", Description = "An unexpected error occurred." }
                });

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(body, JsonOptions));
        }
    }
}
