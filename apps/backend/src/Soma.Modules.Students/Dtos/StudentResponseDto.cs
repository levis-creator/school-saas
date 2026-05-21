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
    string? PhotoUrl,
    // Optimistic-concurrency token. The client must echo this back on update
    // and transfer (UpdateStudentDto.Xmin / TransferStudentDto.Xmin); a stale
    // value is rejected with 409. Without exposing it here, those write-paths
    // are uncallable from the API.
    uint Xmin)
{
    public static StudentResponseDto From(Student s) => new(
        s.Id, s.AdmissionNumber, s.FirstName, s.LastName, s.MiddleName,
        s.DateOfBirth, s.Gender, s.Status, s.CurrentClassId, s.PhotoUrl, s.Xmin);
}
