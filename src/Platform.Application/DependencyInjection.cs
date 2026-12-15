using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Platform.Application.Features.Applications;
using Platform.Application.Features.Auth;
using Platform.Application.Features.Emails;
using Platform.Application.Features.EvaluationAndOnboarding;
using Platform.Application.Features.Interviews;
using Platform.Application.Features.Jobs;
using Platform.Application.Features.LinkedIn;
using Platform.Application.Features.PlatformPosting;
using Platform.Application.Features.Public;
using Platform.Application.Features.Setup;

namespace Platform.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
        services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();

        services.AddScoped<ISetupService, SetupService>();
        services.AddScoped<IValidator<UpdateCompanyProfileRequest>, UpdateCompanyProfileRequestValidator>();
        services.AddScoped<IValidator<UpdateOriginsRequest>, UpdateOriginsRequestValidator>();

        services.AddScoped<IJobService, JobService>();
        services.AddScoped<IValidator<CreateOrUpdateJobRequest>, CreateOrUpdateJobRequestValidator>();

        services.AddScoped<IPublicJobsService, PublicJobsService>();
        services.AddScoped<IPublicApplyService, PublicApplyService>();
        services.AddScoped<IAdminApplicationsService, AdminApplicationsService>();

        services.AddSingleton<ITemplateRenderer, TemplateRenderer>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IValidator<UpsertEmailConnectionRequest>, UpsertEmailConnectionRequestValidator>();
        services.AddScoped<IValidator<UpdateEmailTemplateRequest>, UpdateEmailTemplateRequestValidator>();
        services.AddScoped<IValidator<SendShortlistEmailRequest>, SendShortlistEmailRequestValidator>();

        services.AddScoped<IGoogleConnectionService, GoogleConnectionService>();
        services.AddSingleton<LinkedInTemplateRenderer>();
        services.AddScoped<ILinkedInConnectionService, LinkedInConnectionService>();
        services.AddScoped<ILinkedInTemplateService, LinkedInTemplateService>();
        services.AddScoped<ILinkedInAutoPostService, LinkedInAutoPostService>();
        services.AddScoped<IInterviewService, InterviewService>();
        services.AddScoped<IEvaluationService, EvaluationService>();
        services.AddScoped<IOnboardingService, OnboardingService>();

        services.AddSingleton<IPlatformAdapter>(_ => new ManualPlatformAdapter(Platform.Domain.Enums.JobPlatform.CAREER_PAGE));
        services.AddSingleton<IPlatformAdapter>(_ => new ManualPlatformAdapter(Platform.Domain.Enums.JobPlatform.LINKEDIN));
        services.AddSingleton<IPlatformAdapter>(_ => new ManualPlatformAdapter(Platform.Domain.Enums.JobPlatform.NAUKRI));
        services.AddScoped<IPlatformPostingService, PlatformPostingService>();
        return services;
    }
}
