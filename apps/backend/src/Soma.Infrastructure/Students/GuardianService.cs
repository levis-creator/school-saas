using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Students.Dtos;
using Soma.Modules.Students.Entities;
using Soma.Modules.Students.Services;

namespace Soma.Infrastructure.Students;

public sealed class GuardianService : IGuardianService
{
    private const int SearchLimit = 20;

    private readonly SomaDbContext _db;
    private readonly ICurrentSchool _currentSchool;
    private readonly IAuditService _audit;
    private readonly IStudentDataScope _scope;

    public GuardianService(SomaDbContext db, ICurrentSchool currentSchool, IAuditService audit, IStudentDataScope scope)
    {
        _db = db;
        _currentSchool = currentSchool;
        _audit = audit;
        _scope = scope;
    }

    public async Task<IReadOnlyList<GuardianResponseDto>> ListForStudentAsync(Guid studentId, CancellationToken ct = default)
    {
        await EnsureStudentAsync(studentId, ct);

        // Single round trip: join the link to its guardian. Primary contact
        // first, then alphabetical.
        return await _db.StudentGuardians
            .Where(sg => sg.StudentId == studentId)
            .Join(_db.Guardians, sg => sg.GuardianId, g => g.Id, (sg, g) => new { sg, g })
            .OrderByDescending(x => x.sg.IsPrimaryContact)
            .ThenBy(x => x.g.LastName).ThenBy(x => x.g.FirstName)
            .Select(x => new GuardianResponseDto(
                x.g.Id, x.g.FirstName, x.g.LastName, x.g.Phone, x.g.Email,
                x.g.Relationship, x.sg.IsPrimaryContact, x.g.Xmin, x.g.UserId))
            .ToListAsync(ct);
    }

    public async Task<GuardianResponseDto> CreateForStudentAsync(Guid studentId, CreateGuardianDto request, CancellationToken ct = default)
    {
        await EnsureStudentAsync(studentId, ct);

        var guardian = new Guardian
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _currentSchool.Id,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Phone = request.Phone,
            Email = request.Email,
            Relationship = request.Relationship,
        };
        _db.Guardians.Add(guardian);
        _db.StudentGuardians.Add(new StudentGuardian
        {
            SchoolId = _currentSchool.Id,
            StudentId = studentId,
            GuardianId = guardian.Id,
            IsPrimaryContact = request.IsPrimaryContact,
        });

        if (request.IsPrimaryContact)
        {
            await ClearOtherPrimariesAsync(studentId, guardian.Id, ct);
        }
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(Guardian),
            entityId: guardian.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "guardian.created",
            ct: ct);

        return GuardianResponseDto.From(guardian, request.IsPrimaryContact);
    }

    public async Task<GuardianResponseDto> UpdateAsync(Guid studentId, Guid guardianId, UpdateGuardianDto request, CancellationToken ct = default)
    {
        await EnsureStudentAsync(studentId, ct);
        var link = await FindLinkAsync(studentId, guardianId, ct);
        var guardian = await _db.Guardians.FirstOrDefaultAsync(g => g.Id == guardianId, ct)
            ?? throw new NotFoundException("guardian_not_found", "Guardian not found.");

        if (guardian.Xmin != request.Xmin)
        {
            throw new ConflictException("Guardian was modified by another user; reload before retrying.");
        }

        guardian.FirstName = request.FirstName;
        guardian.LastName = request.LastName;
        guardian.Phone = request.Phone;
        guardian.Email = request.Email;
        guardian.Relationship = request.Relationship;
        link.IsPrimaryContact = request.IsPrimaryContact;

        if (request.IsPrimaryContact)
        {
            await ClearOtherPrimariesAsync(studentId, guardianId, ct);
        }
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(Guardian),
            entityId: guardian.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "guardian.updated",
            ct: ct);

        return GuardianResponseDto.From(guardian, request.IsPrimaryContact);
    }

    public async Task<GuardianResponseDto> LinkExistingAsync(Guid studentId, LinkGuardianDto request, CancellationToken ct = default)
    {
        await EnsureStudentAsync(studentId, ct);
        var guardian = await _db.Guardians.FirstOrDefaultAsync(g => g.Id == request.GuardianId, ct)
            ?? throw new NotFoundException("guardian_not_found", "Guardian not found.");

        var link = await _db.StudentGuardians
            .FirstOrDefaultAsync(sg => sg.StudentId == studentId && sg.GuardianId == guardian.Id, ct);
        if (link is null)
        {
            link = new StudentGuardian
            {
                SchoolId = _currentSchool.Id,
                StudentId = studentId,
                GuardianId = guardian.Id,
                IsPrimaryContact = request.IsPrimaryContact,
            };
            _db.StudentGuardians.Add(link);
        }
        else
        {
            link.IsPrimaryContact = request.IsPrimaryContact;
        }

        if (request.IsPrimaryContact)
        {
            await ClearOtherPrimariesAsync(studentId, guardian.Id, ct);
        }
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(Guardian),
            entityId: guardian.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "guardian.linked",
            ct: ct);

        return GuardianResponseDto.From(guardian, request.IsPrimaryContact);
    }

    public async Task UnlinkAsync(Guid studentId, Guid guardianId, CancellationToken ct = default)
    {
        await EnsureStudentAsync(studentId, ct);
        var link = await FindLinkAsync(studentId, guardianId, ct);

        _db.StudentGuardians.Remove(link);
        await _db.SaveChangesAsync(ct);

        // Orphan cleanup: a guardian with no remaining students is soft-deleted
        // so it stops surfacing in search.
        var stillLinked = await _db.StudentGuardians.AnyAsync(sg => sg.GuardianId == guardianId, ct);
        if (!stillLinked)
        {
            var guardian = await _db.Guardians.FirstOrDefaultAsync(g => g.Id == guardianId, ct);
            if (guardian is not null)
            {
                _db.Guardians.Remove(guardian); // soft-delete via interceptor
                await _db.SaveChangesAsync(ct);
            }
        }

        await _audit.LogAsync(
            entityType: nameof(Guardian),
            entityId: guardianId.ToString(),
            action: AuditAction.BusinessEvent,
            code: "guardian.unlinked",
            ct: ct);
    }

    public async Task<IReadOnlyList<GuardianSearchItemDto>> SearchAsync(string? search, CancellationToken ct = default)
    {
        EnsureTenant();
        var query = _db.Guardians.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(g =>
                EF.Functions.ILike(g.FirstName, pattern)
                || EF.Functions.ILike(g.LastName, pattern)
                || EF.Functions.ILike(g.Phone, pattern));
        }

        return await query
            .OrderBy(g => g.LastName).ThenBy(g => g.FirstName)
            .Take(SearchLimit)
            .Select(g => new GuardianSearchItemDto(g.Id, g.FirstName, g.LastName, g.Phone, g.Relationship))
            .ToListAsync(ct);
    }

    public async Task<GuardianResponseDto> SetUserAsync(Guid studentId, Guid guardianId, Guid? userId, CancellationToken ct = default)
    {
        await EnsureStudentAsync(studentId, ct);
        var link = await FindLinkAsync(studentId, guardianId, ct);
        var guardian = await _db.Guardians.FirstOrDefaultAsync(g => g.Id == guardianId, ct)
            ?? throw new NotFoundException("guardian_not_found", "Guardian not found.");

        if (userId is { } uid)
        {
            await EnsureSchoolMemberAsync(uid, ct);
            var taken = await _db.Guardians.AnyAsync(g => g.UserId == uid && g.Id != guardianId, ct);
            if (taken)
            {
                throw new ConflictException("That user is already linked to another guardian.");
            }
        }

        guardian.UserId = userId;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(Guardian),
            entityId: guardian.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: userId is null ? "guardian.user_unlinked" : "guardian.user_linked",
            ct: ct);

        return GuardianResponseDto.From(guardian, link.IsPrimaryContact);
    }

    private async Task EnsureSchoolMemberAsync(Guid userId, CancellationToken ct)
    {
        var isMember = await _db.SchoolMemberships.AnyAsync(m => m.UserId == userId, ct);
        if (!isMember)
        {
            throw new DomainException("user_not_member", "That user is not a member of this school.");
        }
    }

    private async Task ClearOtherPrimariesAsync(Guid studentId, Guid keepGuardianId, CancellationToken ct)
    {
        var others = await _db.StudentGuardians
            .Where(sg => sg.StudentId == studentId && sg.GuardianId != keepGuardianId && sg.IsPrimaryContact)
            .ToListAsync(ct);
        foreach (var other in others)
        {
            other.IsPrimaryContact = false;
        }
    }

    private async Task<StudentGuardian> FindLinkAsync(Guid studentId, Guid guardianId, CancellationToken ct) =>
        await _db.StudentGuardians.FirstOrDefaultAsync(sg => sg.StudentId == studentId && sg.GuardianId == guardianId, ct)
            ?? throw new NotFoundException("guardian_link_not_found", "This guardian is not linked to the student.");

    private async Task EnsureStudentAsync(Guid studentId, CancellationToken ct)
    {
        EnsureTenant();
        // Scope-aware: write callers (full access) see any existing student;
        // a parent only their children. Out-of-scope reads as not-found so
        // guardian sub-resources can't be used to probe other families.
        var canAccess = await _scope.CanAccessAsync(studentId, ct);
        if (!canAccess)
        {
            throw new NotFoundException("student_not_found", "Student not found.");
        }
    }

    private void EnsureTenant()
    {
        if (!_currentSchool.IsResolved)
        {
            throw new DomainException("no_tenant", "No school is in scope for this request.");
        }
    }
}
