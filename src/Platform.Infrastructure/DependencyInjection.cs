using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Applications;
using Platform.Application.Features.Emails;
using Platform.Application.Features.EvaluationAndOnboarding;
using Platform.Application.Features.Interviews;
using Platform.Application.Features.Jobs;
using Platform.Application.Features.LinkedIn;
using Platform.Application.Features.PlatformPosting;
using Platform.Application.Features.Public;
using Platform.Application.Features.Setup;
using Platform.Infrastructure.Email;
using Platform.Infrastructure.Google;
using Platform.Infrastructure.LinkedIn;
using Platform.Infrastructure.Persistence;
using Platform.Infrastructure.Persistence.Repositories;
using Platform.Infrastructure.Security;
using Platform.Infrastructure.Services;
using Platform.Infrastructure.Storage;

namespace Platform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? "Server=127.0.0.1;Port=3308;Database=job_platform;Uid=platform_user;Pwd=platform_dev_password;";

        var storageRoot = configuration["Storage:Root"] ?? "./storage";

        services.AddDbContext<PlatformDbContext>(options =>
            options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36))));

        var encKey = configuration["Encryption:Key"];
        if (string.IsNullOrWhiteSpace(encKey) || encKey.StartsWith("REPLACE_", StringComparison.Ordinal))
        {
            var env = configuration["ASPNETCORE_ENVIRONMENT"]
                ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                ?? "Production";
            if (string.Equals(env, "Development", StringComparison.OrdinalIgnoreCase)
                || string.Equals(env, "Testing", StringComparison.OrdinalIgnoreCase)
                || EF.IsDesignTime)
            {
                encKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            }
            else
            {
                throw new InvalidOperationException("Encryption:Key must be set to a base64-encoded 32-byte key.");
            }
        }

        services.AddSingleton<ISecretEncryptionService>(_ => new AesGcmEncryptionService(encKey));
        services.AddSingleton<IEmailSender, MailKitEmailSender>();
        services.AddSingleton<IGoogleOAuthClient>(_ => new GoogleOAuthClient(configuration));
        services.AddSingleton<IGoogleCalendarService>(_ => new GoogleCalendarService());
        services.AddSingleton<ILinkedInOAuthClient>(sp => new LinkedInOAuthClient(configuration, sp.GetRequiredService<IClock>()));
        services.AddSingleton<ILinkedInPostClient>(_ => new LinkedInPostClient(configuration));
        services.AddSingleton<ISvgImageRenderer, SvgImageRenderer>();

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHashService, PasswordHashService>();
        services.AddSingleton<ILoginThrottleService, LoginThrottleService>();
        services.AddSingleton<IApplyRateLimiter, ApplyRateLimiter>();
        services.AddSingleton<IHtmlSanitizerService, HtmlSanitizerService>();
        services.AddSingleton<IFileStore>(_ => new LocalFileStore(storageRoot));

        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<ISetupRepository, SetupRepository>();
        services.AddScoped<IJobRepository, JobRepository>();
        services.AddScoped<IPublicJobsRepository, PublicJobsRepository>();
        services.AddScoped<IApplicationRepository, ApplicationRepository>();
        services.AddScoped<IAdminApplicationsRepository, AdminApplicationsRepository>();
        services.AddScoped<IEmailRepository, EmailRepository>();
        services.AddScoped<IGoogleAndInterviewRepository, GoogleAndInterviewRepository>();
        services.AddScoped<ILinkedInRepository, LinkedInRepository>();
        services.AddScoped<IEvaluationAndOnboardingRepository, EvaluationAndOnboardingRepository>();
        services.AddScoped<IPlatformPostingRepository, PlatformPostingRepository>();
        services.AddScoped<OutboxEmailProcessor>();
        services.AddScoped<ICounterService, CounterService>();
        services.AddScoped<IAuditLogger, AuditLogger>();

        return services;
    }
}
