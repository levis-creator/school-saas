using FluentValidation;
using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Validators;

public sealed class UpdateTierDtoValidator : AbstractValidator<UpdateTierDto>
{
    public UpdateTierDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(120);

        RuleFor(x => x.MonthlyPriceKes)
            .InclusiveBetween(0m, 10_000_000m);

        RuleFor(x => x.Features)
            .NotNull()
            .Must(f => f.Count <= 50)
            .WithMessage("A tier cannot list more than 50 features.");

        RuleForEach(x => x.Features)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.SortOrder)
            .InclusiveBetween(0, 1000);

        When(x => x.MaxStudents is not null, () =>
        {
            RuleFor(x => x.MaxStudents!.Value)
                .InclusiveBetween(1, 1_000_000)
                .WithMessage("MaxStudents must be between 1 and 1,000,000 (or null for unlimited).");
        });
        When(x => x.MaxStaff is not null, () =>
        {
            RuleFor(x => x.MaxStaff!.Value)
                .InclusiveBetween(1, 100_000)
                .WithMessage("MaxStaff must be between 1 and 100,000 (or null for unlimited).");
        });
    }
}
