using FluentValidation;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Entities;

namespace Soma.Modules.Platform.Validators;

public sealed class UpdateFeatureOverrideDtoValidator : AbstractValidator<UpdateFeatureOverrideDto>
{
    public UpdateFeatureOverrideDtoValidator()
    {
        RuleFor(x => x.State).IsInEnum();

        When(x => x.State == FeatureOverrideState.ForceDisabled, () =>
        {
            RuleFor(x => x.MaintenanceMessage)
                .NotEmpty()
                .WithMessage("A maintenance message is required when force-disabling a feature.")
                .MaximumLength(500);
        });

        // Stale messages would leak through the API; require the admin to clear
        // the field when restoring a feature so we don't quietly retain old text.
        When(x => x.State != FeatureOverrideState.ForceDisabled, () =>
        {
            RuleFor(x => x.MaintenanceMessage)
                .Must(string.IsNullOrWhiteSpace)
                .WithMessage("Maintenance message must be empty unless force-disabling the feature.");
        });
    }
}
