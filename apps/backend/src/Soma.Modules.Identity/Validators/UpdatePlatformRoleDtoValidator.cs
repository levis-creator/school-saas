using FluentValidation;
using Soma.Modules.Identity.Dtos.PlatformRoles;

namespace Soma.Modules.Identity.Validators;

public sealed class UpdatePlatformRoleDtoValidator : AbstractValidator<UpdatePlatformRoleDto>
{
    public UpdatePlatformRoleDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
