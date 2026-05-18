using FluentValidation;
using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Validators;

public sealed class ChangeSubscriptionTierDtoValidator : AbstractValidator<ChangeSubscriptionTierDto>
{
    public ChangeSubscriptionTierDtoValidator()
    {
        RuleFor(x => x.TierSlug)
            .NotEmpty()
            .MaximumLength(50);
    }
}
