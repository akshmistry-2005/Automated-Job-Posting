using FluentValidation;
using Platform.Domain.Enums;

namespace Platform.Application.Features.Emails;

public sealed class UpsertEmailConnectionRequestValidator : AbstractValidator<UpsertEmailConnectionRequest>
{
    public UpsertEmailConnectionRequestValidator()
    {
        RuleFor(x => x.Host)
            .NotEmpty().WithMessage("SMTP host is required.")
            .MaximumLength(255);

        RuleFor(x => x.Port)
            .InclusiveBetween(1, 65535).WithMessage("SMTP port must be between 1 and 65535.");

        RuleFor(x => x.Security)
            .IsInEnum();

        RuleFor(x => x.Username)
            .MaximumLength(255);

        RuleFor(x => x.Password)
            .MaximumLength(500);

        RuleFor(x => x.FromName)
            .NotEmpty().WithMessage("From name is required.")
            .MaximumLength(200);

        RuleFor(x => x.FromAddress)
            .NotEmpty().WithMessage("From address is required.")
            .EmailAddress().WithMessage("From address must be a valid email.")
            .MaximumLength(255);

        When(x => x.Security != SmtpSecurityMode.NONE, () =>
        {
            RuleFor(x => x.Username)
                .NotEmpty().WithMessage("SMTP username is required for TLS/STARTTLS.");
        });
    }
}

public sealed class UpdateEmailTemplateRequestValidator : AbstractValidator<UpdateEmailTemplateRequest>
{
    public UpdateEmailTemplateRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(255);
        RuleFor(x => x.BodyHtml).NotEmpty().MaximumLength(100_000);
    }
}

public sealed class SendShortlistEmailRequestValidator : AbstractValidator<SendShortlistEmailRequest>
{
    public SendShortlistEmailRequestValidator()
    {
        RuleFor(x => x.ApplicationIds)
            .NotEmpty().WithMessage("Select at least one shortlisted candidate.")
            .Must(ids => ids.Count <= 200).WithMessage("At most 200 candidates can be emailed per batch.");

        RuleFor(x => x.Subject).NotEmpty().MaximumLength(255);
        RuleFor(x => x.BodyHtml).NotEmpty().MaximumLength(100_000);
    }
}
