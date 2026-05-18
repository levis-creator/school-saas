using FluentValidation;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Validators;

public sealed class CreateSubscriptionDtoValidator : AbstractValidator<CreateSubscriptionDto>
{
    private static readonly SubscriptionStatus[] AllowedInitialStatuses =
    [
        SubscriptionStatus.Trial,
        SubscriptionStatus.Active,
    ];

    public CreateSubscriptionDtoValidator()
    {
        RuleFor(x => x.SchoolId).NotEmpty();

        RuleFor(x => x.TierSlug)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.Status)
            .Must(s => AllowedInitialStatuses.Contains(s))
            .WithMessage("New subscriptions can only be created in Trial or Active status.");

        // 1 day to 5 years — anything outside is almost certainly a unit mix-up
        // (months vs days) and should fail loudly rather than create a malformed
        // billing window.
        When(x => x.PeriodDays is not null, () =>
        {
            RuleFor(x => x.PeriodDays!.Value)
                .InclusiveBetween(1, 365 * 5);
        });
    }
}
