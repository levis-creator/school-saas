using Soma.Modules.Students.Entities;

namespace Soma.Modules.Students.Dtos;

public sealed record UpdateStudentDto(
    string FirstName,
    string LastName,
    string? MiddleName,
    DateOnly DateOfBirth,
    Gender Gender,
    StudentStatus Status,
    uint Xmin);
