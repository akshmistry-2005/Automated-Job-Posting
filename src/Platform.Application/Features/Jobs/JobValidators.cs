using FluentValidation;

namespace Platform.Application.Features.Jobs;

public sealed class CreateOrUpdateJobRequestValidator : AbstractValidator<CreateOrUpdateJobRequest>
{
    public CreateOrUpdateJobRequestValidator()
    {
        RuleFor(x => x.PostingDate).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Department).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Designation).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(150);
        RuleFor(x => x.YearsOfExperience).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Vacancies).InclusiveBetween(1, 1000);
        RuleFor(x => x.Skills)
            .NotEmpty().WithMessage("At least one skill is required.")
            .Must(s => s.Any(item => !string.IsNullOrWhiteSpace(item))).WithMessage("At least one valid skill is required.");
        RuleFor(x => x.DescriptionHtml).NotEmpty().WithMessage("Job description is required.");
        RuleFor(x => x.Platforms)
            .NotEmpty().WithMessage("At least one posting platform must be selected.");
    }
}
