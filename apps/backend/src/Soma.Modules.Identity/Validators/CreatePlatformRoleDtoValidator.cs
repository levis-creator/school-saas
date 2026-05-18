using FluentValidation;
using Soma.Modules.Identity.Dtos.PlatformRoles;

namespace Soma.Modules.Identity.Validators;

public sealed class CreatePlatformRoleDtoValidator : AbstractValidator<CreatePlatformRoleDto>
{
    public CreatePlatformRoleDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleForEach(x => x.Permissions).NotEmpty().MaximumLength(100);
    }
}
