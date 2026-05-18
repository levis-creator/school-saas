using FluentValidation;
using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Validators;

public sealed class MarkInvoicePaidDtoValidator : AbstractValidator<MarkInvoicePaidDto>
{
    public MarkInvoicePaidDtoValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
        // Reference (M-Pesa receipt or bank ref) is optional but capped so
        // operators can't paste arbitrarily long blobs.
        RuleFor(x => x.Reference!).MaximumLength(100).When(x => x.Reference is not null);
    }
}

public sealed class VoidInvoiceDtoValidator : AbstractValidator<VoidInvoiceDto>
{
    public VoidInvoiceDtoValidator()
    {
        // Void is destructive enough that we make the reason mandatory.
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}
