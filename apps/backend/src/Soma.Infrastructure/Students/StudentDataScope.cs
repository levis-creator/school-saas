using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Permissions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Students.Entities;
using Soma.Modules.Students.Services;

namespace Soma.Infrastructure.Students;

public sealed class StudentDataScope : IStudentDataScope
{
    // school_owner bypasses permission checks entirely (PermissionHandler), so
    // its token may not carry the students.read claim — treat it as full access.
    private const string SchoolOwnerSlug = "school_owner";

    private readonly SomaDbContext _db;
    private readonly ICurrentUser _user;

    public StudentDataScope(SomaDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public IQueryable<Student> Filter(IQueryable<Student> students)
    {
        if (HasFullAccess)
        {
            return students;
        }

        var userId = _user.Id;
        var canOwn = _user.Permissions.Contains(SomaPermissions.StudentsReadOwn);
        var canChildren = _user.Permissions.Contains(SomaPermissions.StudentsReadChildren);

        // The children predicate is a correlated EXISTS: a guardian of this
        // student is linked to the current user. The DbSet query filters apply
        // inside the subquery too (tenant + soft-delete), so deleted guardians
        // and other tenants don't leak in.
        if (canOwn && canChildren)
        {
            return students.Where(s => s.UserId == userId
                || _db.StudentGuardians.Any(sg => sg.StudentId == s.Id
                    && _db.Guardians.Any(g => g.Id == sg.GuardianId && g.UserId == userId)));
        }
        if (canChildren)
        {
            return students.Where(s => _db.StudentGuardians.Any(sg => sg.StudentId == s.Id
                && _db.Guardians.Any(g => g.Id == sg.GuardianId && g.UserId == userId)));
        }
        if (canOwn)
        {
            return students.Where(s => s.UserId == userId);
        }

        // Gate passed without a recognised read scope — return nothing rather
        // than the full roster (fail closed).
        return students.Where(_ => false);
    }

    public Task<bool> CanAccessAsync(Guid studentId, CancellationToken ct = default) =>
        Filter(_db.Students.Where(s => s.Id == studentId)).AnyAsync(ct);

    private bool HasFullAccess =>
        _user.RoleSlug == SchoolOwnerSlug || _user.Permissions.Contains(SomaPermissions.StudentsRead);
}
