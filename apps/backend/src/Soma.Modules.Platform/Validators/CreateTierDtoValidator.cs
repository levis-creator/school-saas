using System.Text.RegularExpressions;
using FluentValidation;
using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Validators;

public sealed partial class CreateTierDtoValidator : AbstractValidator<CreateTierDto>
{
    // Slugs are URL-/JWT-/CLI-safe identifiers: lowercase alphanumerics and
    // hyphens, 2–50 chars. Matches the seeded values (starter/growth/pro) and
    // keeps the public pricing page free of awkward URLs.
    [GeneratedRegex(@"^[a-z][a-z0-9-]{1,49}$")]
    private static partial Regex SlugRegex();

    public CreateTierDtoValidator()
    {
        RuleFor(x => x.Slug)
            .NotEmpty()
            .MaximumLength(50)
            .Matches(SlugRegex())
            .WithMessage("Slug must be lowercase alphanumerics or hyphens, starting with a letter (2–50 chars).");

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(120);

        // Stored as numeric(12,2). Negative prices are nonsensical for a tier;
        // a hard upper bound of 10M KES catches accidental ×100 / ×1000 typos.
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

        // null = unlimited. A positive value caps the tenant; zero would mean
        // "this tier permits zero students/staff" which is functionally a
        // disabled tier and confusing — reject it loudly.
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
