using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Platform.Application.Common.Interfaces;
using Platform.Application.Common.Models;

namespace Platform.Api.Middleware;

public sealed class TenantAndCsrfMiddleware
{
    public const string TenantSlugHeader = "x-tenant-slug";
    public const string CsrfCookieName = "platform.csrf";
    public const string CsrfHeaderName = "x-csrf-token";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> SafeMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Get,
        HttpMethods.Head,
        HttpMethods.Options,
        HttpMethods.Trace
    };

    private readonly RequestDelegate _next;

    public TenantAndCsrfMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ITenantContext tenantContext,
        ITenantRepository tenantRepository)
    {
        var path = context.Request.Path;

        if (path.StartsWithSegments("/api/v1/public", StringComparison.OrdinalIgnoreCase))
        {
            if (HttpMethods.IsOptions(context.Request.Method))
            {
                await _next(context);
                return;
            }

            var slug = context.Request.Headers[TenantSlugHeader].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(slug))
            {
                await WriteErrorAsync(context, StatusCodes.Status404NotFound, "TENANT_NOT_FOUND", "Tenant was not found.");
                return;
            }

            var tenant = await tenantRepository.FindActiveBySlugAsync(slug, context.RequestAborted);
            if (tenant is null)
            {
                await WriteErrorAsync(context, StatusCodes.Status404NotFound, "TENANT_NOT_FOUND", "Tenant was not found.");
                return;
            }

            tenantContext.SetTenant(tenant.Id, tenant.Slug);
            await _next(context);
            return;
        }

        if (RequiresAdminTenantOrCsrf(path))
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var tenantIdClaim = context.User.FindFirst("tenant_id")?.Value;
                var tenantSlugClaim = context.User.FindFirst("tenant_slug")?.Value;
                if (long.TryParse(tenantIdClaim, out var tenantId) && !string.IsNullOrWhiteSpace(tenantSlugClaim))
                {
                    tenantContext.SetTenant(tenantId, tenantSlugClaim);
                }

                if (!SafeMethods.Contains(context.Request.Method) && !IsValidCsrf(context.Request))
                {
                    await WriteErrorAsync(context, StatusCodes.Status403Forbidden, "CSRF_INVALID", "Invalid or missing CSRF token.");
                    return;
                }
            }
        }

        await _next(context);
    }

    private static bool RequiresAdminTenantOrCsrf(PathString path) =>
        path.StartsWithSegments("/api/v1/admin", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/api/v1/auth/logout", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/api/v1/auth/change-password", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/api/v1/auth/me", StringComparison.OrdinalIgnoreCase);

    private static bool IsValidCsrf(HttpRequest request)
    {
        var cookieToken = request.Cookies[CsrfCookieName];
        var headerToken = request.Headers[CsrfHeaderName].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(cookieToken) || string.IsNullOrWhiteSpace(headerToken))
        {
            return false;
        }

        var cookieBytes = Encoding.UTF8.GetBytes(cookieToken);
        var headerBytes = Encoding.UTF8.GetBytes(headerToken);
        return cookieBytes.Length == headerBytes.Length
            && CryptographicOperations.FixedTimeEquals(cookieBytes, headerBytes);
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string code, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(
            new ApiErrorResponse(new ApiErrorDetail(code, message)),
            JsonOptions);
    }
}
