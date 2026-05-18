using System.Text.RegularExpressions;
using FluentValidation;
using Soma.Common.Subdomains;
using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Validators;

public sealed partial class CreatePlatformSchoolDtoValidator : AbstractValidator<CreatePlatformSchoolDto>
{
    public const int NotesMaxBytes = 2048;

    [GeneratedRegex("^#[0-9a-fA-F]{6}$", RegexOptions.CultureInvariant)]
    private static partial Regex BrandColorRegex();

    public CreatePlatformSchoolDtoValidator()
    {
        RuleFor(x => x.Subdomain)
            .NotEmpty()
            .MaximumLength(63)
            .Must(SubdomainPolicy.IsValidFormat)
            .WithMessage("Subdomain may only contain lowercase letters, digits, and hyphens.")
            .Must(s => !SubdomainPolicy.IsReserved(SubdomainPolicy.Normalize(s)))
            .WithMessage("Subdomain is reserved.");

        RuleFor(x => x.SchoolName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TierSlug).NotEmpty().MaximumLength(50);
        RuleFor(x => x.OwnerEmail).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(x => x.OwnerFirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.OwnerLastName).NotEmpty().MaximumLength(100);

        When(x => x.BrandPrimaryColor is not null, () =>
        {
            RuleFor(x => x.BrandPrimaryColor!)
                .Must(c => BrandColorRegex().IsMatch(c))
                .WithMessage("BrandPrimaryColor must be a hex value like #1e40af.");
        });

        // 2 KB cap measured in UTF-8 bytes — operators sometimes paste long
        // call notes; runaway audit-log payloads are the failure mode we want
        // to prevent here.
        When(x => x.Notes is not null, () =>
        {
            RuleFor(x => x.Notes!)
                .Must(n => System.Text.Encoding.UTF8.GetByteCount(n) <= NotesMaxBytes)
                .WithMessage($"Notes must be {NotesMaxBytes} bytes or fewer.");
        });
    }
}

public sealed class CheckSubdomainDtoValidator : AbstractValidator<CheckSubdomainDto>
{
    public CheckSubdomainDtoValidator()
    {
        RuleFor(x => x.Subdomain).NotEmpty().MaximumLength(63);
    }
}
