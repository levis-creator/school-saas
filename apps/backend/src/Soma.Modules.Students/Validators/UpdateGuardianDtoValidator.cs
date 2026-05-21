using FluentValidation;
using Soma.Modules.Students.Dtos;

namespace Soma.Modules.Students.Validators;

public sealed class UpdateGuardianDtoValidator : AbstractValidator<UpdateGuardianDto>
{
    public UpdateGuardianDtoValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Phone)
            .NotEmpty()
            .Must(p => CreateGuardianDtoValidator.PhonePattern().IsMatch(p))
            .WithMessage("Enter a valid phone number.");
        RuleFor(x => x.Email).EmailAddress().MaximumLength(320).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Relationship).MaximumLength(50);
    }
}
