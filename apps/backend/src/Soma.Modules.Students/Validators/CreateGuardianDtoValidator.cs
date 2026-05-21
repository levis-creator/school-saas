using System.Text.RegularExpressions;
using FluentValidation;
using Soma.Modules.Students.Dtos;

namespace Soma.Modules.Students.Validators;

public sealed partial class CreateGuardianDtoValidator : AbstractValidator<CreateGuardianDto>
{
    // Permissive phone shape: digits with optional leading +, spaces or hyphens.
    [GeneratedRegex(@"^\+?[0-9][0-9\s\-]{6,19}$")]
    internal static partial Regex PhonePattern();

    public CreateGuardianDtoValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Phone)
            .NotEmpty()
            .Must(p => PhonePattern().IsMatch(p))
            .WithMessage("Enter a valid phone number.");
        RuleFor(x => x.Email).EmailAddress().MaximumLength(320).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Relationship).MaximumLength(50);
    }
}
