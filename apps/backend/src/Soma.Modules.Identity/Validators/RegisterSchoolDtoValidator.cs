using System.Text.RegularExpressions;
using FluentValidation;
using Soma.Modules.Identity.Dtos.Public;

namespace Soma.Modules.Identity.Validators;

public sealed partial class RegisterSchoolDtoValidator : AbstractValidator<RegisterSchoolDto>
{
    [GeneratedRegex(@"^[a-z][a-z0-9-]{1,61}[a-z0-9]$")]
    private static partial Regex SubdomainPattern();

    public RegisterSchoolDtoValidator()
    {
        RuleFor(x => x.Subdomain)
            .NotEmpty()
            .MinimumLength(3).MaximumLength(63)
            .Must(s => SubdomainPattern().IsMatch(s))
            .WithMessage("Subdomain must be lowercase, start with a letter, and contain only letters, digits, and hyphens.");

        RuleFor(x => x.SchoolName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.OwnerEmail).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(x => x.OwnerFirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.OwnerLastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.OwnerPassword).NotEmpty().MinimumLength(8).MaximumLength(200);
    }
}
