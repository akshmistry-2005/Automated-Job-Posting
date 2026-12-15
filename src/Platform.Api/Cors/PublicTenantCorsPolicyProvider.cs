using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using Platform.Application.Common.Interfaces;

namespace Platform.Api.Cors;

public sealed class PublicTenantCorsPolicyProvider : ICorsPolicyProvider
{
    public const string PolicyName = "PublicTenantPolicy";

    private readonly DefaultCorsPolicyProvider _fallback;

    public PublicTenantCorsPolicyProvider(IOptions<CorsOptions> options)
    {
        _fallback = new DefaultCorsPolicyProvider(options);
    }

    public async Task<CorsPolicy?> GetPolicyAsync(HttpContext context, string? policyName)
    {
        if (!string.Equals(policyName, PolicyName, StringComparison.Ordinal))
        {
            return await _fallback.GetPolicyAsync(context, policyName);
        }

        var requestOrigin = context.Request.Headers.Origin.FirstOrDefault()?.Trim().TrimEnd('/');
        if (string.IsNullOrWhiteSpace(requestOrigin))
        {
            return new CorsPolicyBuilder().Build();
        }

        var tenantRepo = context.RequestServices.GetRequiredService<ITenantRepository>();
        var slug = context.Request.Headers["x-tenant-slug"].FirstOrDefault();

        var allowedOrigins = string.IsNullOrWhiteSpace(slug)
            ? await tenantRepo.GetAllActiveOriginsAsync(context.RequestAborted)
            : await tenantRepo.GetActiveOriginsBySlugAsync(slug, context.RequestAborted);

        var matched = allowedOrigins.FirstOrDefault(o =>
            string.Equals(o.TrimEnd('/'), requestOrigin, StringComparison.OrdinalIgnoreCase));

        if (matched is null)
        {
            return new CorsPolicyBuilder().Build();
        }

        return new CorsPolicyBuilder()
            .WithOrigins(matched)
            .WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Options)
            .WithHeaders("x-tenant-slug", "content-type")
            .Build();
    }
}
