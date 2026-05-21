namespace Soma.Modules.Students.Dtos;

// Links (or, with a null UserId, unlinks) a Student or Guardian to a user
// account. The user must be a member of the current school.
public sealed record LinkUserDto(Guid? UserId);
