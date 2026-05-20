using FluentValidation;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Entities;

namespace Soma.Modules.Platform.Validators;

public sealed class UpsertSchoolFeatureOverrideDtoValidator : AbstractValidator<UpsertSchoolFeatureOverrideDto>
{
    public UpsertSchoolFeatureOverrideDtoValidator()
    {
        // Per-school overrides are disable-only by design: granting a feature
        // to a single school regardless of tier should go through a tier/plan
        // change. Force-enable here would also bypass billing.
        RuleFor(x => x.State)
            .Must(s => s == FeatureOverrideState.Default || s == FeatureOverrideState.ForceDisabled)
            .WithMessage("Per-school overrides can only be Default or ForceDisabled.");

        When(x => x.State == FeatureOverrideState.ForceDisabled, () =>
        {
            RuleFor(x => x.MaintenanceMessage)
                .NotEmpty()
                .WithMessage("A maintenance message is required when force-disabling a feature for a school.")
                .MaximumLength(500);
        });

        // Mirror the global-override behaviour: when restoring to Default the
        // admin must clear the field so stale text isn't quietly retained.
        When(x => x.State != FeatureOverrideState.ForceDisabled, () =>
        {
            RuleFor(x => x.MaintenanceMessage)
                .Must(string.IsNullOrWhiteSpace)
                .WithMessage("Maintenance message must be empty unless force-disabling the feature.");
        });
    }
}
