using FluentValidation;
using Soma.Modules.Identity.Dtos.Auth;

namespace Soma.Modules.Identity.Validators;

public sealed class AcceptInviteDtoValidator : AbstractValidator<AcceptInviteDto>
{
    public AcceptInviteDtoValidator()
    {
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(200);
    }
}
