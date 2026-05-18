using Soma.Modules.Students.Entities;

namespace Soma.Modules.Students.Dtos;

public sealed record CreateStudentDto(
    string AdmissionNumber,
    string FirstName,
    string LastName,
    string? MiddleName,
    DateOnly DateOfBirth,
    Gender Gender,
    Guid? CurrentClassId);
