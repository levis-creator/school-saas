using System.Text.RegularExpressions;
using FluentValidation;
using Soma.Modules.Students.Dtos;

namespace Soma.Modules.Students.Validators;

public sealed partial class CreateStudentDtoValidator : AbstractValidator<CreateStudentDto>
{
    [GeneratedRegex(@"^[A-Z0-9/\-]{3,50}$")]
    private static partial Regex AdmissionNumberPattern();

    public CreateStudentDtoValidator()
    {
        RuleFor(x => x.AdmissionNumber)
            .NotEmpty()
            .Must(s => AdmissionNumberPattern().IsMatch(s))
            .WithMessage("Admission number must be 3-50 uppercase alphanumeric, slash, or hyphen characters.");

        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MiddleName).MaximumLength(100);
        RuleFor(x => x.Gender).IsInEnum();

        RuleFor(x => x.DateOfBirth)
            .Must(d => d <= DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("Date of birth cannot be in the future.")
            .Must(d => d >= DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-100)))
            .WithMessage("Date of birth is unreasonably old.");
    }
}
