using FluentValidation;
using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Validators;

public sealed class SuspendSubscriptionDtoValidator : AbstractValidator<SuspendSubscriptionDto>
{
    public SuspendSubscriptionDtoValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("A reason is required to suspend a subscription.")
            .MaximumLength(500);
    }
}

public sealed class CancelSubscriptionDtoValidator : AbstractValidator<CancelSubscriptionDto>
{
    public CancelSubscriptionDtoValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("A reason is required to cancel a subscription.")
            .MaximumLength(500);
    }
}
