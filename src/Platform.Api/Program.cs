using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Platform.Api.Cors;
using Platform.Api.HostedServices;
using Platform.Api.Middleware;
using Platform.Application;
using Platform.Application.Common.Models;
using Platform.Infrastructure;
using Platform.Infrastructure.Persistence;
using Serilog;
using Serilog.Formatting.Compact;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    var candidatePaths = new[]
    {
        Path.Combine(Directory.GetCurrentDirectory(), ".env"),
        Path.Combine(builder.Environment.ContentRootPath, ".env"),
        Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", ".env"))
    };
    var envPath = candidatePaths.FirstOrDefault(File.Exists);

    if (!string.IsNullOrEmpty(envPath))
    {
        var envOverrides = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var rawLine in File.ReadAllLines(envPath))
        {
            var line = rawLine.Trim().TrimStart('\uFEFF');
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
            {
                continue;
            }

            var eqIdx = line.IndexOf('=', StringComparison.Ordinal);
            if (eqIdx <= 0)
            {
                continue;
            }

            var key = line[..eqIdx].Trim().TrimStart('\uFEFF').Replace("__", ":", StringComparison.Ordinal);
            var val = line[(eqIdx + 1)..].Trim().Trim('"');
            if (!string.IsNullOrEmpty(key) && string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                envOverrides[key] = val;
            }
        }

        if (envOverrides.Count > 0)
        {
            builder.Configuration.AddInMemoryCollection(envOverrides);
        }
    }
}

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(new CompactJsonFormatter()));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<OutboxEmailBackgroundService>();

var isLocal = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing");

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "platform.session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = isLocal ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events = new CookieAuthenticationEvents
        {
            OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsJsonAsync(
                    new ApiErrorResponse(new ApiErrorDetail("UNAUTHORIZED", "Authentication is required.")),
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));
            },
            OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsJsonAsync(
                    new ApiErrorResponse(new ApiErrorDetail("FORBIDDEN", "Access is denied.")),
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));
            }
        };
    });

var portalOrigin = builder.Configuration["Cors:PortalOrigin"] ?? "http://localhost:4300";
builder.Services.AddCors(options =>
{
    options.AddPolicy("PortalPolicy", policy =>
        policy.WithOrigins(portalOrigin)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

builder.Services.AddSingleton<ICorsPolicyProvider, PublicTenantCorsPolicyProvider>();
builder.Services.AddAuthorization();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddOpenApi();

var app = builder.Build();

if (args.Contains("--seed", StringComparer.OrdinalIgnoreCase))
{
    var resetSeedPassword = args.Contains("--reset-seed-password", StringComparer.OrdinalIgnoreCase);
    await DatabaseSeeder.MigrateAndSeedAsync(app.Services, resetSeedPassword);
    return;
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseMiddleware<TenantAndCsrfMiddleware>();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program;
