using Soma.Modules.Students.Entities;

namespace Soma.Modules.Students.Services;

// Narrows student data to what the current user may see, based on which student
// read permission(s) they hold:
//   - students.read           → full roster (no narrowing)
//   - students.read.children  → students they're a guardian of (Guardian.UserId)
//   - students.read.own       → the single student linked to them (Student.UserId)
// This is the data-scoping layer that complements permission gating: every
// student/guardian read path runs through it so a parent/student can't reach
// another family's records even though the endpoint permits "a read".
public interface IStudentDataScope
{
    // Restricts a Student query to the rows the current user may see.
    IQueryable<Student> Filter(IQueryable<Student> students);

    // Whether the current user may access a specific student (exists AND in
    // scope). Used by single-record reads and guardian sub-resources.
    Task<bool> CanAccessAsync(Guid studentId, CancellationToken ct = default);
}
