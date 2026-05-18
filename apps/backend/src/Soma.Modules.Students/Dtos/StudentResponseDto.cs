using Soma.Modules.Students.Entities;

namespace Soma.Modules.Students.Dtos;

public sealed record StudentResponseDto(
    Guid Id,
    string AdmissionNumber,
    string FirstName,
    string LastName,
    string? MiddleName,
    DateOnly DateOfBirth,
    Gender Gender,
    StudentStatus Status,
    Guid? CurrentClassId,
    string? PhotoUrl)
{
    public static StudentResponseDto From(Student s) => new(
        s.Id, s.AdmissionNumber, s.FirstName, s.LastName, s.MiddleName,
        s.DateOfBirth, s.Gender, s.Status, s.CurrentClassId, s.PhotoUrl);
}
