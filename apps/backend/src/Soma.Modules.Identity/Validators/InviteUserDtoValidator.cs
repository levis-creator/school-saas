using FluentValidation;
using Soma.Modules.Identity.Dtos.Users;

namespace Soma.Modules.Identity.Validators;

public sealed class InviteUserDtoValidator : AbstractValidator<InviteUserDto>
{
    public InviteUserDtoValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.RoleSlug).NotEmpty().MaximumLength(50);
    }
}
