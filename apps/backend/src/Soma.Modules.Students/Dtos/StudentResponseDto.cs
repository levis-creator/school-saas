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
    // Relative API path to the student's photo, or null if none. The client
    // serves it through the authed proxy (GET students/{id}/photo); the `v`
    // query busts the cache when the photo changes. The entity stores the raw
    // storage key — never exposed here.
    string? PhotoUrl,
    // Optimistic-concurrency token. The client must echo this back on update
    // and transfer (UpdateStudentDto.Xmin / TransferStudentDto.Xmin); a stale
    // value is rejected with 409. Without exposing it here, those write-paths
    // are uncallable from the API.
    uint Xmin,
    // Linked user account (the student's own login), or null. Drives the
    // own-record data scope and the link UI.
    Guid? UserId)
{
    public static StudentResponseDto From(Student s) => new(
        s.Id, s.AdmissionNumber, s.FirstName, s.LastName, s.MiddleName,
        s.DateOfBirth, s.Gender, s.Status, s.CurrentClassId,
        s.PhotoUrl is null ? null : $"students/{s.Id}/photo?v={s.Xmin}",
        s.Xmin, s.UserId);
}
