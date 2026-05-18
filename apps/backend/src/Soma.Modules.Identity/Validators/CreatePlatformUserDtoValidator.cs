using FluentValidation;
using Soma.Modules.Identity.Dtos.PlatformUsers;

namespace Soma.Modules.Identity.Validators;

public sealed class CreatePlatformUserDtoValidator : AbstractValidator<CreatePlatformUserDto>
{
    // Allowed platform role slugs — seeded by SystemSeeder (PlatformRoles).
    // Hard-coded here because the set is fixed and small; if it grows we
    // promote this to a registry. Avoids a DB roundtrip for validation.
    private static readonly string[] AllowedRoleSlugs =
    [
        "super_admin",
        "support_agent",
        "billing_manager",
        "technical_admin",
        "content_manager"
    ];

    public CreatePlatformUserDtoValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.RoleSlug)
            .NotEmpty()
            .Must(slug => AllowedRoleSlugs.Contains(slug))
            .WithMessage($"RoleSlug must be one of: {string.Join(", ", AllowedRoleSlugs)}.");
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(12).WithMessage("Password must be at least 12 characters.")
            .MaximumLength(200);
    }
}
