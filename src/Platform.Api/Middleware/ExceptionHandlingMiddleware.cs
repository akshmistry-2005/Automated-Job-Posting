using System.Text.Json;
using Platform.Application.Common.Models;
using Platform.Domain.Exceptions;

namespace Platform.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (DomainException ex)
        {
            context.Response.StatusCode = ex.HttpStatus;
            context.Response.ContentType = "application/json";
            var payload = new ApiErrorResponse(new ApiErrorDetail(ex.Code, ex.Message, ex.Fields));
            await context.Response.WriteAsJsonAsync(payload, JsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception while processing request {Method} {Path}", context.Request.Method, context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";
            var payload = new ApiErrorResponse(new ApiErrorDetail("SERVER_ERROR", "An unexpected error occurred."));
            await context.Response.WriteAsJsonAsync(payload, JsonOptions);
        }
    }
}
