using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Soma.Common.Features;
using Soma.Common.Permissions;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Students.Entities;

namespace Soma.Infrastructure.Persistence.Seeders;

public sealed class SystemSeeder
{
    // PlatformDbContext is used here (not SomaDbContext) because the seeder
    // writes across tenants — school_subscriptions, school_memberships, etc.
    // The platform context connects via the `soma_platform` Postgres role,
    // which has BYPASSRLS, so RLS policies don't block these inserts.
    private readonly PlatformDbContext _db;
    private readonly ILogger<SystemSeeder> _logger;
    private readonly SystemSeederOptions _options;
    private readonly IPasswordHasher<User> _userHasher;
    private readonly IPasswordHasher<PlatformUser> _platformHasher;

    public SystemSeeder(
        PlatformDbContext db,
        ILogger<SystemSeeder> logger,
        SystemSeederOptions options,
        IPasswordHasher<User> userHasher,
        IPasswordHasher<PlatformUser> platformHasher)
    {
        _db = db;
        _logger = logger;
        _options = options;
        _userHasher = userHasher;
        _platformHasher = platformHasher;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await SeedPermissionsAsync(ct);
        await SeedSystemRolesAsync(ct);
        await SeedSubscriptionTiersAsync(ct);
        await SeedPlatformRolesAsync(ct);
        await SeedPlatformRolePermissionsAsync(ct);
        await SeedPlatformSuperAdminAsync(ct);

        if (_options.SeedDevTenant)
        {
            await SeedDevSchoolAsync(ct);
        }
    }

    private async Task SeedPermissionsAsync(CancellationToken ct)
    {
        var existing = await _db.Permissions
            .Select(p => p.Code)
            .ToListAsync(ct);
        var existingSet = existing.ToHashSet();

        var toAdd = SomaPermissionRegistry.All
            .Where(code => !existingSet.Contains(code))
            .Select(code => new Permission
            {
                Id = Guid.CreateVersion7(),
                Code = code,
                Description = code,
            })
            .ToList();

        if (toAdd.Count > 0)
        {
            _db.Permissions.AddRange(toAdd);
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Seeded {Count} permissions", toAdd.Count);
        }
    }

    private async Task SeedSystemRolesAsync(CancellationToken ct)
    {
        var permissionMap = await _db.Permissions
            .ToDictionaryAsync(p => p.Code, p => p.Id, ct);

        foreach (var def in SystemRoleDefinitions.Roles)
        {
            var role = await _db.Roles
                .FirstOrDefaultAsync(r => r.SchoolId == null && r.Slug == def.Slug, ct);

            if (role is null)
            {
                role = new Role
                {
                    Id = Guid.CreateVersion7(),
                    SchoolId = null,
                    Slug = def.Slug,
                    Name = def.Name,
                    Description = def.Description,
                    IsSystem = true,
                    CreatedAt = DateTimeOffset.UtcNow,
                };
                _db.Roles.Add(role);
                await _db.SaveChangesAsync(ct);
                _logger.LogInformation("Seeded system role {Slug}", def.Slug);
            }

            var currentLinks = await _db.RolePermissions
                .Where(rp => rp.RoleId == role.Id)
                .Select(rp => rp.PermissionId)
                .ToListAsync(ct);
            var currentSet = currentLinks.ToHashSet();

            var desired = def.Permissions
                .Where(p => permissionMap.ContainsKey(p))
                .Select(p => permissionMap[p])
                .ToHashSet();

            var toAdd = desired.Except(currentSet)
                .Select(pid => new RolePermission { RoleId = role.Id, PermissionId = pid })
                .ToList();

            // Reconcile: system-role permissions are authoritative, so drop
            // links no longer in the definition (e.g. students.read superseded
            // by students.read.own/.children for the student/parent roles).
            var toRemove = await _db.RolePermissions
                .Where(rp => rp.RoleId == role.Id && !desired.Contains(rp.PermissionId))
                .ToListAsync(ct);

            if (toAdd.Count > 0 || toRemove.Count > 0)
            {
                _db.RolePermissions.AddRange(toAdd);
                _db.RolePermissions.RemoveRange(toRemove);
                await _db.SaveChangesAsync(ct);
            }
        }
    }

    private async Task SeedSubscriptionTiersAsync(CancellationToken ct)
    {
        // null = unlimited. Numbers chosen as starting defaults; operators can
        // tune them later via the tier-management page.
        var defs = new (string Slug, string Name, decimal Price, IReadOnlyList<string> Features, int Order, int? MaxStudents, int? MaxStaff)[]
        {
            ("starter", "Starter", 2_500m, TierFeatures.Starter, 1,   200,   20),
            ("growth",  "Growth",  5_000m, TierFeatures.Growth,  2, 1_000,  100),
            ("pro",     "Pro",    10_000m, TierFeatures.Pro,     3,  null, null),
        };

        foreach (var def in defs)
        {
            var tier = await _db.SubscriptionTiers.FirstOrDefaultAsync(t => t.Slug == def.Slug, ct);
            if (tier is null)
            {
                _db.SubscriptionTiers.Add(new SubscriptionTier
                {
                    Id = Guid.CreateVersion7(),
                    Slug = def.Slug,
                    Name = def.Name,
                    MonthlyPriceKes = def.Price,
                    Features = def.Features.ToList(),
                    SortOrder = def.Order,
                    IsActive = true,
                    MaxStudents = def.MaxStudents,
                    MaxStaff = def.MaxStaff,
                });
                await _db.SaveChangesAsync(ct);
                _logger.LogInformation("Seeded subscription tier {Slug}", def.Slug);
            }
            else
            {
                // Additive reconciliation: bring the existing row up to date with
                // any new baseline features the code now declares. We deliberately
                // do NOT remove features absent from the code list — operators may
                // have added bespoke entitlements via the tier-management UI and
                // an overzealous seeder would clobber those on every restart.
                var missing = def.Features.Except(tier.Features).ToList();
                if (missing.Count > 0)
                {
                    tier.Features = tier.Features.Concat(missing).ToList();
                    await _db.SaveChangesAsync(ct);
                    _logger.LogInformation(
                        "Added {Count} baseline feature(s) to existing tier {Slug}: {Features}",
                        missing.Count, def.Slug, string.Join(", ", missing));
                }
            }
        }
    }

    private async Task SeedPlatformRolesAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var def in SystemRoleDefinitions.PlatformRoles)
        {
            var existing = await _db.Set<PlatformRole>().FirstOrDefaultAsync(r => r.Slug == def.Slug, ct);
            if (existing is null)
            {
                _db.Set<PlatformRole>().Add(new PlatformRole
                {
                    Id = Guid.CreateVersion7(),
                    Slug = def.Slug,
                    Name = def.Name,
                    Description = def.Description,
                    IsSystem = true,
                    CreatedAt = now,
                });
                await _db.SaveChangesAsync(ct);
                _logger.LogInformation("Seeded platform role {Slug}", def.Slug);
            }
            else if (!existing.IsSystem)
            {
                // Defensive backfill: pre-migration rows have IsSystem=false.
                // Anything matching a seeded slug must be flagged as system.
                existing.IsSystem = true;
                if (existing.CreatedAt == default)
                {
                    existing.CreatedAt = now;
                }
                await _db.SaveChangesAsync(ct);
                _logger.LogInformation("Backfilled IsSystem=true on platform role {Slug}", def.Slug);
            }
        }
    }

    // Seeds default permission sets for each platform role.
    //
    // super_admin: always reconciled to the full registry so adding a new
    // permission code never silently locks anyone out.
    // Other roles: defaults applied ONLY when the role has zero permissions in
    // the DB. Once an operator customises a role via the UI, the seeder leaves
    // it alone — otherwise legitimate restrictions would be reverted on every
    // boot, which would be a nasty foot-gun.
    private async Task SeedPlatformRolePermissionsAsync(CancellationToken ct)
    {
        var roles = await _db.Set<PlatformRole>().ToListAsync(ct);
        var existingByRole = (await _db.Set<PlatformRolePermission>().ToListAsync(ct))
            .GroupBy(rp => rp.RoleId)
            .ToDictionary(g => g.Key, g => g.Select(rp => rp.PermissionCode).ToHashSet());

        var now = DateTimeOffset.UtcNow;
        var totalAdded = 0;

        foreach (var role in roles)
        {
            var existingSet = existingByRole.GetValueOrDefault(role.Id, new HashSet<string>());

            IReadOnlyList<string> desired;
            if (role.Slug == "super_admin")
            {
                // Reconcile to the full registry every boot.
                desired = PlatformPermissionRegistry.All;
            }
            else if (existingSet.Count == 0)
            {
                // First boot for this role — apply its default set from the registry.
                var def = SystemRoleDefinitions.PlatformRoles.FirstOrDefault(d => d.Slug == role.Slug);
                desired = def?.DefaultPermissions ?? Array.Empty<string>();
            }
            else
            {
                // Operator has already customised — leave it alone.
                continue;
            }

            var toAdd = desired
                .Where(code => !existingSet.Contains(code))
                .Select(code => new PlatformRolePermission
                {
                    RoleId = role.Id,
                    PermissionCode = code,
                    CreatedAt = now,
                })
                .ToList();

            if (toAdd.Count > 0)
            {
                _db.Set<PlatformRolePermission>().AddRange(toAdd);
                _logger.LogInformation(
                    "Seeded {Count} default permissions for platform role {Slug}",
                    toAdd.Count, role.Slug);
                totalAdded += toAdd.Count;
            }
        }

        if (totalAdded > 0)
        {
            await _db.SaveChangesAsync(ct);
        }
    }

    private async Task SeedPlatformSuperAdminAsync(CancellationToken ct)
    {
        var superAdminRole = await _db.Set<PlatformRole>()
            .FirstAsync(r => r.Slug == "super_admin", ct);

        var existing = await _db.Set<PlatformUser>()
            .FirstOrDefaultAsync(u => u.Email == _options.PlatformSuperAdminEmail, ct);
        if (existing is not null)
        {
            return;
        }

        var user = new PlatformUser
        {
            Id = Guid.CreateVersion7(),
            Email = _options.PlatformSuperAdminEmail,
            FirstName = "Platform",
            LastName = "Admin",
            RoleId = superAdminRole.Id,
            Status = UserStatus.Active,
            CreatedAt = DateTimeOffset.UtcNow,
            PasswordHash = "placeholder",
        };
        user.PasswordHash = _platformHasher.HashPassword(user, _options.PlatformSuperAdminPassword);
        _db.Set<PlatformUser>().Add(user);
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Seeded platform super_admin {Email}", _options.PlatformSuperAdminEmail);
    }

    private async Task SeedDevSchoolAsync(CancellationToken ct)
    {
        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Subdomain == _options.DevSchoolSubdomain, ct);
        if (school is null)
        {
            school = new School
            {
                Id = Guid.CreateVersion7(),
                Subdomain = _options.DevSchoolSubdomain,
                Name = _options.DevSchoolName,
                Status = SchoolStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow,
            };
            _db.Schools.Add(school);
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Seeded dev school {Subdomain}", _options.DevSchoolSubdomain);
        }

        var starterTier = await _db.SubscriptionTiers.FirstAsync(t => t.Slug == "starter", ct);
        // The seeder runs without a tenant scope, so it must bypass the SomaDbContext
        // tenant filter for ITenantScoped entities (subscriptions, memberships, etc.).
        var hasSubscription = await _db.SchoolSubscriptions
            .IgnoreQueryFilters()
            .AnyAsync(s => s.SchoolId == school.Id, ct);
        if (!hasSubscription)
        {
            _db.SchoolSubscriptions.Add(new SchoolSubscription
            {
                Id = Guid.CreateVersion7(),
                SchoolId = school.Id,
                TierId = starterTier.Id,
                Status = SubscriptionStatus.Trial,
                StartedAt = DateTimeOffset.UtcNow,
                CurrentPeriodEndsAt = DateTimeOffset.UtcNow.AddDays(30),
                CreatedAt = DateTimeOffset.UtcNow,
            });
            await _db.SaveChangesAsync(ct);
        }

        var owner = await _db.Users.FirstOrDefaultAsync(u => u.Email == _options.DevSchoolOwnerEmail, ct);
        if (owner is null)
        {
            owner = new User
            {
                Id = Guid.CreateVersion7(),
                Email = _options.DevSchoolOwnerEmail,
                FirstName = "Demo",
                LastName = "Owner",
                Status = UserStatus.Active,
                EmailVerifiedAt = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow,
                PasswordHash = "placeholder",
            };
            owner.PasswordHash = _userHasher.HashPassword(owner, _options.DevSchoolOwnerPassword);
            _db.Users.Add(owner);
            await _db.SaveChangesAsync(ct);
        }

        await ReconcileDevPasswordAsync(owner, _options.DevSchoolOwnerPassword, ct);

        var ownerRole = await _db.Roles.FirstAsync(r => r.SchoolId == null && r.Slug == "school_owner", ct);
        var hasMembership = await _db.SchoolMemberships
            .IgnoreQueryFilters()
            .AnyAsync(m => m.SchoolId == school.Id && m.UserId == owner.Id, ct);
        if (!hasMembership)
        {
            _db.SchoolMemberships.Add(new SchoolMembership
            {
                Id = Guid.CreateVersion7(),
                SchoolId = school.Id,
                UserId = owner.Id,
                RoleId = ownerRole.Id,
                Status = SchoolMembershipStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow,
            });
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Seeded school_owner membership for {Email}", _options.DevSchoolOwnerEmail);
        }

        if (_options.SeedDevSampleData)
        {
            await SeedDevSampleDataAsync(school, ct);
        }
    }

    // Demo classes, students, and a couple of non-owner logins so the tenant
    // dashboard (Students module) isn't empty in dev. All login-able accounts
    // share the dev owner password. Every step is idempotent — the seeder runs
    // on each startup.
    private async Task SeedDevSampleDataAsync(School school, CancellationToken ct)
    {
        await EnsureSchoolUserAsync(school, "teacher@kilimani.local", "Demo", "Teacher", "class_teacher", ct);
        var studentUser = await EnsureSchoolUserAsync(school, "student@kilimani.local", "Demo", "Student", "student", ct);
        var parentUser = await EnsureSchoolUserAsync(school, "parent@kilimani.local", "Demo", "Parent", "parent", ct);

        await EnsureDemoRosterAsync(school, ct);
        await EnsureDemoLinksAsync(school, studentUser.Id, parentUser.Id, ct);
    }

    // Seeds the roster once. If any student already exists for the school,
    // assume the demo data is present and leave it (and any operator edits)
    // alone. The student↔account and guardian links are reconciled separately
    // (EnsureDemoLinksAsync) so they apply to an already-seeded DB too.
    private async Task EnsureDemoRosterAsync(School school, CancellationToken ct)
    {
        if (await _db.Students.IgnoreQueryFilters().AnyAsync(s => s.SchoolId == school.Id, ct))
        {
            return;
        }

        var grade4 = await EnsureClassAsync(school, "Grade 4 Simba", "Grade 4", "2026", ct);
        var grade5 = await EnsureClassAsync(school, "Grade 5 Chui", "Grade 5", "2026", ct);

        var now = DateTimeOffset.UtcNow;
        static DateOnly Dob(int age) => DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-age));

        _db.Students.AddRange(
            NewStudent(school, "ADM-001", "Asha", "Mwangi", Gender.Female, StudentStatus.Active, grade4, Dob(10), now),
            NewStudent(school, "ADM-002", "Brian", "Otieno", Gender.Male, StudentStatus.Active, grade4, Dob(10), now),
            NewStudent(school, "ADM-003", "Carol", "Wanjiru", Gender.Female, StudentStatus.Active, grade4, Dob(9), now),
            NewStudent(school, "ADM-004", "David", "Kemboi", Gender.Male, StudentStatus.Active, grade5, Dob(11), now),
            NewStudent(school, "ADM-005", "Esther", "Achieng", Gender.Female, StudentStatus.Suspended, grade5, Dob(11), now),
            NewStudent(school, "ADM-006", "Faith", "Njeri", Gender.Female, StudentStatus.Active, null, Dob(12), now));
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Seeded demo classes + students for {Subdomain}", _options.DevSchoolSubdomain);
    }

    private static Student NewStudent(
        School school, string admission, string first, string last,
        Gender gender, StudentStatus status, Guid? classId, DateOnly dob, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        SchoolId = school.Id,
        AdmissionNumber = admission,
        FirstName = first,
        LastName = last,
        DateOfBirth = dob,
        Gender = gender,
        Status = status,
        CurrentClassId = classId,
        CreatedAt = now,
    };

    // Class has no DbSet on PlatformDbContext, but its configuration is applied
    // (ApplyConfigurationsFromAssembly(typeof(Student).Assembly)), so Set<Class>
    // resolves against the same table the tenant context uses.
    private async Task<Guid> EnsureClassAsync(
        School school, string name, string level, string academicYear, CancellationToken ct)
    {
        var existing = await _db.Set<Class>()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.SchoolId == school.Id && c.Name == name, ct);
        if (existing is not null)
        {
            return existing.Id;
        }

        var klass = new Class
        {
            Id = Guid.CreateVersion7(),
            SchoolId = school.Id,
            Name = name,
            Level = level,
            AcademicYear = academicYear,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        _db.Set<Class>().Add(klass);
        await _db.SaveChangesAsync(ct);
        return klass.Id;
    }

    // Dev-only: bring an existing dev account's password into line with config
    // so an already-seeded DB picks up a changed password without a wipe. Only
    // writes when the stored hash doesn't already match, so it doesn't churn
    // the row (and its UpdatedAt) on every startup.
    private async Task ReconcileDevPasswordAsync(User user, string password, CancellationToken ct)
    {
        if (_userHasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed)
        {
            return;
        }
        user.PasswordHash = _userHasher.HashPassword(user, password);
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Reconciled dev password for {Email}", user.Email);
    }

    private async Task<User> EnsureSchoolUserAsync(
        School school, string email, string firstName, string lastName, string roleSlug, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
        {
            user = new User
            {
                Id = Guid.CreateVersion7(),
                Email = email,
                FirstName = firstName,
                LastName = lastName,
                Status = UserStatus.Active,
                EmailVerifiedAt = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow,
                PasswordHash = "placeholder",
            };
            user.PasswordHash = _userHasher.HashPassword(user, _options.DevSchoolOwnerPassword);
            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);
        }

        await ReconcileDevPasswordAsync(user, _options.DevSchoolOwnerPassword, ct);

        var role = await _db.Roles.FirstAsync(r => r.SchoolId == null && r.Slug == roleSlug, ct);
        var hasMembership = await _db.SchoolMemberships
            .IgnoreQueryFilters()
            .AnyAsync(m => m.SchoolId == school.Id && m.UserId == user.Id, ct);
        if (!hasMembership)
        {
            _db.SchoolMemberships.Add(new SchoolMembership
            {
                Id = Guid.CreateVersion7(),
                SchoolId = school.Id,
                UserId = user.Id,
                RoleId = role.Id,
                Status = SchoolMembershipStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow,
            });
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Seeded {Role} membership for {Email}", roleSlug, email);
        }

        return user;
    }

    // Wires the demo logins into the data-scoping model so the scoped roles
    // have something to see:
    //   - student@ is linked to ADM-001 (drives students.read.own),
    //   - parent@ is a guardian of ADM-001 + ADM-002 (drives
    //     students.read.children via Guardian.UserId -> StudentGuardian).
    // Self-healing + idempotent: it reconciles links on every run, so a dev DB
    // seeded before these links existed picks them up without a wipe. No-ops if
    // the roster isn't present.
    private async Task EnsureDemoLinksAsync(
        School school, Guid studentUserId, Guid parentUserId, CancellationToken ct)
    {
        var byAdmission = await _db.Students
            .IgnoreQueryFilters()
            .Where(s => s.SchoolId == school.Id)
            .ToDictionaryAsync(s => s.AdmissionNumber, ct);

        if (!byAdmission.TryGetValue("ADM-001", out var firstBorn))
        {
            return; // roster not seeded — nothing to link.
        }

        // Own-record link: student@ IS ADM-001 (who is in a class already).
        if (firstBorn.UserId != studentUserId)
        {
            firstBorn.UserId = studentUserId;
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Linked student login to {Admission}", firstBorn.AdmissionNumber);
        }

        // Guardian linked to parent@, guarding ADM-001 + ADM-002.
        var guardian = await _db.Set<Guardian>()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(g => g.SchoolId == school.Id && g.UserId == parentUserId, ct);
        if (guardian is null)
        {
            guardian = new Guardian
            {
                Id = Guid.CreateVersion7(),
                SchoolId = school.Id,
                FirstName = "Mary",
                LastName = "Mwangi",
                Phone = "+254700000001",
                Email = "parent@kilimani.local",
                Relationship = "Mother",
                UserId = parentUserId,
                CreatedAt = DateTimeOffset.UtcNow,
            };
            _db.Set<Guardian>().Add(guardian);
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Seeded guardian linked to parent login");
        }

        foreach (var admission in new[] { "ADM-001", "ADM-002" })
        {
            if (!byAdmission.TryGetValue(admission, out var student))
            {
                continue;
            }
            var alreadyLinked = await _db.Set<StudentGuardian>()
                .IgnoreQueryFilters()
                .AnyAsync(sg => sg.StudentId == student.Id && sg.GuardianId == guardian.Id, ct);
            if (!alreadyLinked)
            {
                _db.Set<StudentGuardian>().Add(new StudentGuardian
                {
                    SchoolId = school.Id,
                    StudentId = student.Id,
                    GuardianId = guardian.Id,
                    IsPrimaryContact = admission == "ADM-001",
                });
                await _db.SaveChangesAsync(ct);
            }
        }
    }
}
