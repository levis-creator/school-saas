using FluentValidation;
using Soma.Modules.Identity.Dtos.Users;

namespace Soma.Modules.Identity.Validators;

public sealed class AssignRoleDtoValidator : AbstractValidator<AssignRoleDto>
{
    public AssignRoleDtoValidator()
    {
        RuleFor(x => x.RoleSlug).NotEmpty().MaximumLength(50);
    }
}
