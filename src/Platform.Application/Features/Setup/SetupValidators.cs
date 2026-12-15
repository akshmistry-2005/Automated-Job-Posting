using FluentValidation;

namespace Platform.Application.Features.Setup;

public sealed class UpdateCompanyProfileRequestValidator : AbstractValidator<UpdateCompanyProfileRequest>
{
    public UpdateCompanyProfileRequestValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.ContactEmail).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.HrName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.HrEmail).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.CareerSiteBaseUrl)
            .NotEmpty()
            .MaximumLength(500)
            .Must(BeValidHttpUrl).WithMessage("Career site base URL must be a valid http or https URL.");
        RuleFor(x => x.JobIdPadWidth).InclusiveBetween(3, 8);
    }

    private static bool BeValidHttpUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}

public sealed class UpdateOriginsRequestValidator : AbstractValidator<UpdateOriginsRequest>
{
    public UpdateOriginsRequestValidator()
    {
        RuleFor(x => x.Origins).NotNull();
        RuleForEach(x => x.Origins)
            .NotEmpty()
            .MaximumLength(255)
            .Must(BeValidOrigin).WithMessage("Each origin must be a valid http or https origin without a trailing slash or path.");
    }

    private static bool BeValidOrigin(string? origin)
    {
        if (string.IsNullOrWhiteSpace(origin) || origin.EndsWith('/'))
        {
            return false;
        }

        return Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && uri.PathAndQuery == "/"
            && string.IsNullOrEmpty(uri.Fragment)
            && string.IsNullOrEmpty(uri.UserInfo);
    }
}
