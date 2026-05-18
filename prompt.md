# Soma — School Management SaaS (Kenya)

## Master AI Coding Prompt — v1.0 (.NET 8)

> **Swahili:** *Soma* — to study, to read.
> **Tagline:** "School, simplified." / "Shule yako, rahisi zaidi."

This document is the single source of truth for building the Soma backend. Every architectural decision, pattern, naming convention, and integration approach is locked here. AI coding tools and human contributors must reference this file before generating or modifying code.

**Hard rule:** if a decision is not in this document, ask before improvising.

---

## Table of Contents

1. [Product Overview](#1-product-overview)
2. [Architecture Decisions — Locked](#2-architecture-decisions--locked)
3. [Solution Structure](#3-solution-structure)
4. [Tech Stack](#4-tech-stack)
5. [Multi-Tenancy](#5-multi-tenancy)
6. [Authentication & Authorization (RBAC)](#6-authentication--authorization-rbac)
7. [EF Core & Database](#7-ef-core--database)
8. [Module Template](#8-module-template)
9. [Background Jobs (Hangfire)](#9-background-jobs-hangfire)
10. [PDF Generation (QuestPDF)](#10-pdf-generation-questpdf)
11. [M-Pesa Integration](#11-m-pesa-integration)
12. [SMS Integration (Africa's Talking)](#12-sms-integration-africas-talking)
13. [Email Integration (Resend)](#13-email-integration-resend)
14. [File Storage](#14-file-storage)
15. [Auditing](#15-auditing)
16. [Cross-Cutting Patterns](#16-cross-cutting-patterns)
17. [Local Development with Docker](#17-local-development-with-docker)
18. [Build Order](#18-build-order)
19. [Engineering Rules — Always Follow](#19-engineering-rules--always-follow)

---

## 1. Product Overview

Soma is a multi-tenant, subscription-based School Management SaaS built specifically for Kenyan primary and secondary schools. Multiple schools run on the same codebase; each is completely isolated:

- Own subdomain: `schoolname.soma.co.ke`
- Own data scoped by `school_id` on every row
- Own branding (logo, primary colour)
- Own role/permission configuration
- Pays a monthly M-Pesa subscription

The platform owner manages all schools from a separate super admin console at `admin.soma.co.ke`.

This is a real commercial SaaS. Decisions must be production-quality, secure, auditable, and aligned with the **Kenya Data Protection Act 2019**.

### Apps in the monorepo

| App | URL | Stack | Purpose |
|---|---|---|---|
| `frontend` | `[school].soma.co.ke` | Nuxt 3 SSR | School dashboard |
| `platform-admin` | `admin.soma.co.ke` | Nuxt 3 SSR | Super admin console |
| `marketing` | `soma.co.ke` | Nuxt Content SSG | Public marketing site |
| `docs` | `help.soma.co.ke` | Nuxt Content SSG | Help documentation |
| `backend` | `api.soma.co.ke` | **.NET 8 / ASP.NET Core** | REST API |

This document covers the **backend only**. Frontend architecture is documented separately.

### Subscription tiers

Prices stored in `subscription_tiers` table — **never hardcoded** anywhere in code.

| Tier | Default Price | Features |
|---|---|---|
| Starter | KES 2,500/mo | students, fees, academics, attendance, timetable, reports |
| Growth | KES 5,000/mo | + communications, bulk_sms, audit_log, data_export, id_cards, custom_roles |
| Pro | KES 10,000/mo | + analytics, whatsapp |

`GET /public/pricing` is `[AllowAnonymous]` — always fetch live for pricing pages.

---

## 2. Architecture Decisions — Locked

These are non-negotiable. If a future requirement seems to need overriding one of these, **stop and discuss** before changing.

| Decision | Choice | Why |
|---|---|---|
| Pattern | **Modular Monolith** | No microservices, no CQRS, no event bus until proven need |
| Module boundaries | **Project-per-module** in one solution | Compile-time enforcement of boundaries |
| Database | **Shared PostgreSQL** with `school_id` scoping | Pragmatic for join-heavy domain |
| ORM | **EF Core 8** (code-first) | Single DbContext shared across modules |
| DI | **Built-in** `Microsoft.Extensions.DependencyInjection` | No need for Autofac etc. |
| Auth | **Two JWT schemes** — `SchoolScheme` + `PlatformScheme` | Cannot be exchanged |
| Authorization | **Policy-based** with claim requirements | JWT carries permissions + features |
| Tenancy | **Subdomain + EF query filters + Postgres RLS** | Three layers of defense |
| Background jobs | **Hangfire** with Postgres storage | No Redis required |
| PDF | **QuestPDF** | No Chromium, native C# |
| File storage | **`IStorageService`** abstraction; R2 in prod, local in dev | Swap by registration |
| Validation | **FluentValidation** | Better than DataAnnotations for complex rules |
| Error shape | **RFC 7807 ProblemDetails** | Standardized |
| Logging | **Serilog** with structured fields | `school_id` on every entry |
| API docs | **Swashbuckle / OpenAPI** (dev only) | `/swagger` not exposed in prod |
| Rate limiting | **Built-in `AddRateLimiter()`** (.NET 8) | Per-tenant + per-IP |
| Containers | **Docker Compose** only | Kubernetes is overkill |
| Testing | **xUnit + WebApplicationFactory** | Integration > unit for this product |
| Mapping | **Manual** (static `From()` factories) | No AutoMapper |
| Hosting | **Railway / Render / Azure App Service ZAF North** | Closest to Kenya |

### Explicitly NOT doing

- ❌ Microservices
- ❌ CQRS / MediatR (at MVP)
- ❌ GraphQL
- ❌ Event bus / domain events
- ❌ Kubernetes
- ❌ AutoMapper
- ❌ Separate read models
- ❌ Multi-database-per-tenant
- ❌ TierGuard (features array IS the tier gate)

---

## 3. Solution Structure

```
Soma.sln
├── src/
│   ├── Soma.Api/                          # ASP.NET Core host
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json
│   │   ├── Middleware/
│   │   │   ├── TenantResolutionMiddleware.cs
│   │   │   ├── ExceptionHandlingMiddleware.cs
│   │   │   └── CorrelationIdMiddleware.cs
│   │   ├── Filters/
│   │   │   └── ValidationFilter.cs
│   │   └── Extensions/
│   │       └── ServiceCollectionExtensions.cs
│   │
│   ├── Soma.Common/                       # Shared kernel
│   │   ├── Abstractions/                  # ICurrentSchool, ICurrentUser, IClock
│   │   ├── Dtos/                          # PaginationDto, PaginatedResponse<T>
│   │   ├── Exceptions/                    # DomainException, NotFoundException, etc.
│   │   ├── Results/                       # Result<T> if used
│   │   └── Utils/                         # Sanitiser, PhoneNumber, KenyanId
│   │
│   ├── Soma.Infrastructure/               # External concerns
│   │   ├── Persistence/
│   │   │   ├── SomaDbContext.cs
│   │   │   ├── PlatformDbContext.cs
│   │   │   ├── Interceptors/              # Audit, Tenant, SoftDelete
│   │   │   ├── Conventions/
│   │   │   └── Migrations/
│   │   ├── Storage/                       # IStorageService impls
│   │   ├── Mpesa/                         # Daraja HTTP client
│   │   ├── Sms/                           # Africa's Talking client
│   │   ├── Email/                         # Resend client
│   │   ├── Pdf/                           # QuestPDF documents
│   │   ├── Auth/                          # JWT issuance, permission resolver
│   │   └── BackgroundJobs/                # Hangfire setup, recurring jobs
│   │
│   ├── Soma.Modules.Identity/             # auth, users, roles, permissions, schools
│   ├── Soma.Modules.Students/
│   ├── Soma.Modules.Fees/
│   ├── Soma.Modules.Academics/
│   ├── Soma.Modules.Attendance/
│   ├── Soma.Modules.Timetable/
│   ├── Soma.Modules.ReportCards/
│   ├── Soma.Modules.Communications/
│   ├── Soma.Modules.Audit/
│   ├── Soma.Modules.Billing/              # subscriptions, M-Pesa subscription payments
│   └── Soma.Modules.Platform/             # super admin console backend
│
└── tests/
    ├── Soma.Api.IntegrationTests/         # WebApplicationFactory-based
    └── Soma.Modules.*.UnitTests/          # Per-module pure logic tests
```

### Project reference rules

Enforced via `.csproj` references. A reviewer should reject any PR that violates these.

```
Soma.Common                ← (no references)
Soma.Infrastructure        ← Soma.Common
Soma.Modules.{Name}        ← Soma.Common, Soma.Infrastructure
Soma.Api                   ← all of the above
```

**Modules must not reference each other.** If module A needs functionality from module B, expose it via an interface in `Soma.Common.Abstractions` and inject. This keeps boundaries enforceable by the compiler.

### Module project internal shape

Every module project follows the same skeleton. AI tools generating a new module must use this layout exactly:

```
Soma.Modules.{Name}/
├── {Name}Module.cs                # public static class with AddXxxModule(IServiceCollection)
├── Controllers/
│   └── {Entity}Controller.cs
├── Services/
│   ├── I{Entity}Service.cs
│   └── {Entity}Service.cs
├── Dtos/
│   ├── Create{Entity}Dto.cs
│   ├── Update{Entity}Dto.cs
│   ├── {Entity}ResponseDto.cs
│   └── {Entity}ListItemDto.cs     # smaller shape for list views
├── Entities/
│   └── {Entity}.cs
├── Configurations/                # EF Core IEntityTypeConfiguration<T>
│   └── {Entity}Configuration.cs
├── Validators/                    # FluentValidation
│   ├── Create{Entity}DtoValidator.cs
│   └── Update{Entity}DtoValidator.cs
└── Permissions/
    └── {Name}Permissions.cs       # public static class with const string permission codes
```

`{Name}Module.cs` is the **only** public surface the API project needs to know about:

```csharp
namespace Soma.Modules.Students;

public static class StudentsModule
{
    public static IServiceCollection AddStudentsModule(this IServiceCollection services)
    {
        services.AddScoped<IStudentService, StudentService>();
        services.AddValidatorsFromAssemblyContaining<CreateStudentDtoValidator>();
        return services;
    }
}
```

Then in `Program.cs`:

```csharp
builder.Services
    .AddIdentityModule()
    .AddStudentsModule()
    .AddFeesModule()
    .AddAcademicsModule()
    // ... etc
    ;
```
---

## 4. Tech Stack

### Runtime
- **.NET 8** (LTS, until Nov 2026 — plan upgrade to .NET 10 LTS in 2026)
- **ASP.NET Core 8** — Controllers (not Minimal APIs — better organized at this size)

### Data
- **PostgreSQL 15** — primary database
- **Entity Framework Core 8** — ORM
- **Npgsql.EntityFrameworkCore.PostgreSQL** — provider
- **Hangfire.PostgreSql** — background job storage

### NuGet packages (locked baseline)

```xml
<!-- Soma.Api -->
<PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="8.*" />
<PackageReference Include="Swashbuckle.AspNetCore" Version="6.*" />
<PackageReference Include="Serilog.AspNetCore" Version="8.*" />
<PackageReference Include="Serilog.Sinks.Console" Version="5.*" />
<PackageReference Include="Serilog.Sinks.Seq" Version="7.*" />
<PackageReference Include="Hangfire.AspNetCore" Version="1.8.*" />
<PackageReference Include="Hangfire.PostgreSql" Version="1.20.*" />
<PackageReference Include="FluentValidation.AspNetCore" Version="11.*" />

<!-- Soma.Infrastructure -->
<PackageReference Include="Microsoft.EntityFrameworkCore" Version="8.*" />
<PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="8.*" />
<PackageReference Include="QuestPDF" Version="2024.*" />
<PackageReference Include="AWSSDK.S3" Version="3.*" />            <!-- R2 is S3-compatible -->
<PackageReference Include="System.IdentityModel.Tokens.Jwt" Version="7.*" />
<PackageReference Include="StackExchange.Redis" Version="2.*" />  <!-- optional: force_refresh flag, caching -->

<!-- Soma.Common -->
<PackageReference Include="FluentValidation" Version="11.*" />
```

### External services

| Service | Purpose | Notes |
|---|---|---|
| **Cloudflare R2** | File storage | S3-compatible, free tier covers MVP |
| **Cloudflare DNS + SSL** | Wildcard cert | DNS-01 for `*.soma.co.ke` |
| **Resend** | Transactional email | Simple API, generous free tier |
| **Safaricom Daraja** | M-Pesa STK Push + C2B Paybill | Production + sandbox URLs |
| **Africa's Talking** | SMS + OTP (Phase 1) | Kenyan-first SMS provider |
| **Meta WhatsApp Business API** | WhatsApp (Phase 2 — Pro tier only) | Defer until tier 3 schools onboard |
| **Sentry** | Error tracking | Wired before launch, not after |
| **Seq** or **Better Stack** | Log aggregation | Structured JSON logs with school_id |

### Hosting (MVP → scale path)

1. **MVP:** Railway or Render — push-to-deploy, ~$20/mo, single container
2. **Growth:** Azure App Service, **South Africa North** region (~40ms from Kenya)
3. **Scale:** Same Azure region, add read replicas, R2 for static assets, Cloudflare CDN

Do **not** use US/EU regions for primary hosting — latency to Kenyan users will be 200ms+.

---

## 5. Multi-Tenancy

**This is the most important section of this document.** A single cross-tenant data leak is a KDPA 2019 incident involving children's data. Defence in depth is mandatory.

### Three layers of isolation

```
┌─────────────────────────────────────────────────────────────┐
│  Layer 1: TenantResolutionMiddleware                        │
│  Reads Host header → looks up school → HttpContext.Items    │
└─────────────────────────────────────────────────────────────┘
                            ↓
┌─────────────────────────────────────────────────────────────┐
│  Layer 2: EF Core Global Query Filters                      │
│  Every tenant entity: WHERE school_id = @current            │
│  Impossible to forget — applied at the ORM level            │
└─────────────────────────────────────────────────────────────┘
                            ↓
┌─────────────────────────────────────────────────────────────┐
│  Layer 3: PostgreSQL Row-Level Security (RLS)               │
│  SET app.current_school_id per connection                   │
│  Database refuses cross-tenant reads/writes — final guard   │
└─────────────────────────────────────────────────────────────┘
```

### Layer 1 — Subdomain resolution

**`Soma.Common.Abstractions.ICurrentSchool`**

```csharp
namespace Soma.Common.Abstractions;

public interface ICurrentSchool
{
    Guid Id { get; }
    string Subdomain { get; }
    string Name { get; }
    string SubscriptionTierSlug { get; }
    bool IsResolved { get; }
}
```

**`Soma.Api.Middleware.TenantResolutionMiddleware`**

```csharp
public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IMemoryCache _cache;
    // ...

    public async Task Invoke(HttpContext context, SomaDbContext db, CurrentSchoolHolder holder)
    {
        var host = context.Request.Host.Host;          // e.g. "kilimani.soma.co.ke" or "kilimani.lvh.me"
        var subdomain = ExtractSubdomain(host);        // "kilimani"

        if (IsReservedSubdomain(subdomain))            // "admin", "api", "www", "help", null
        {
            await _next(context);
            return;
        }

        var school = await _cache.GetOrCreateAsync($"school:{subdomain}", async entry =>
        {
            entry.SlidingExpiration = TimeSpan.FromMinutes(5);
            return await db.Schools
                .Where(s => s.Subdomain == subdomain && s.Status == SchoolStatus.Active)
                .Select(s => new ResolvedSchool(s.Id, s.Subdomain, s.Name, s.SubscriptionTierSlug))
                .FirstOrDefaultAsync();
        });

        if (school is null)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsJsonAsync(new { error = "school_not_found" });
            return;
        }

        holder.Set(school);
        context.Items["CurrentSchool"] = school;
        await _next(context);
    }
}
```

Notes:
- `CurrentSchoolHolder` is a scoped service holding the resolved school for the request lifetime.
- Subdomain extraction must handle `*.lvh.me` for local dev (`lvh.me` always resolves to `127.0.0.1`).
- Reserved subdomains: `admin`, `api`, `www`, `help`, `app`, `status`. Add to `appsettings.json`.

### Layer 2 — EF Core Global Query Filters

In `SomaDbContext.OnModelCreating`:

```csharp
// Inject ICurrentSchool into the DbContext via constructor
private readonly ICurrentSchool _currentSchool;

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // Apply tenant filter to every entity implementing ITenantScoped
    foreach (var entityType in modelBuilder.Model.GetEntityTypes())
    {
        if (typeof(ITenantScoped).IsAssignableFrom(entityType.ClrType))
        {
            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var property = Expression.Property(parameter, nameof(ITenantScoped.SchoolId));
            var schoolIdProp = Expression.Property(
                Expression.Constant(this), nameof(CurrentSchoolId));
            var body = Expression.Equal(property, schoolIdProp);
            var lambda = Expression.Lambda(body, parameter);
            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
        }
    }
}

private Guid CurrentSchoolId => _currentSchool.IsResolved
    ? _currentSchool.Id
    : Guid.Empty;   // Empty matches no row — fail closed
```

**Marker interface:**

```csharp
namespace Soma.Common.Abstractions;

public interface ITenantScoped
{
    Guid SchoolId { get; }
}
```

Every entity that belongs to a school implements `ITenantScoped`:

```csharp
public class Student : ITenantScoped
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }     // automatically filtered
    public string FirstName { get; set; }
    // ...
}
```

**Bypassing the filter** — only allowed in three places:
1. `PlatformDbContext` (super admin) — different DbContext, no filter
2. Background jobs that process across schools (use `.IgnoreQueryFilters()` explicitly + log)
3. M-Pesa callback handler (no JWT, no tenant — uses raw query by `CheckoutRequestID`)

Any other `IgnoreQueryFilters()` call is a code smell — require review approval.

### Layer 3 — PostgreSQL Row-Level Security

**`TenantSessionInterceptor`** sets the Postgres session variable on every command:

```csharp
public class TenantSessionInterceptor : DbCommandInterceptor
{
    private readonly ICurrentSchool _currentSchool;

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, ...)
    {
        if (_currentSchool.IsResolved)
        {
            await using var setVar = command.Connection!.CreateCommand();
            setVar.CommandText = "SET LOCAL app.current_school_id = @schoolId";
            // ... parameter binding ...
            await setVar.ExecuteNonQueryAsync();
        }
        return result;
    }
}
```

**Migration: enable RLS on tenant tables**

```sql
ALTER TABLE students ENABLE ROW LEVEL SECURITY;
ALTER TABLE students FORCE ROW LEVEL SECURITY;   -- applies even to table owner

CREATE POLICY students_tenant_isolation ON students
    USING (school_id = current_setting('app.current_school_id', true)::uuid);

CREATE POLICY students_tenant_insert ON students
    FOR INSERT WITH CHECK (school_id = current_setting('app.current_school_id', true)::uuid);
```

Apply the same pattern to every tenant-scoped table. A migration generator script lives in `tools/rls-migrations/`.

The application connection uses a **non-superuser** Postgres role (`soma_app`) that has table privileges but is subject to RLS. The migrations user (`soma_admin`) bypasses RLS for schema changes.

### Local dev

```
HOSTS:
  127.0.0.1   lvh.me              # resolves automatically — no /etc/hosts edit needed
  127.0.0.1   *.lvh.me            # any subdomain

CONFIG:
  BaseDomain         = "lvh.me"
  BaseDomainParts    = 2
```

`lvh.me` is a public DNS service that resolves all subdomains to 127.0.0.1. No `/etc/hosts` editing required.

### Cache invalidation

When a school's tier changes (upgrade/downgrade), invalidate the school cache **and** publish a `force_refresh:{schoolId}` flag to Redis. The auth pipeline checks this flag and re-issues JWTs with new features on the next request. (See §6.)

### Testing tenant isolation

Mandatory integration tests in `Soma.Api.IntegrationTests`:

- Login as school A → request `/students` → assert only school A's students returned
- Login as school A → try to fetch a student belonging to school B by ID → expect 404 (not 403 — don't leak existence)
- Login as school A → POST a student with `schoolId` of school B in body → assert ignored, written with school A's ID
- Direct DB query as `soma_app` role without session variable → assert zero rows returned

These tests run on every PR.
---

## 6. Authentication & Authorization (RBAC)

### Two completely separate authentication schemes

```csharp
builder.Services.AddAuthentication()
    .AddJwtBearer("SchoolScheme", opts =>
    {
        opts.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = config["Jwt:School:Issuer"],          // "soma-school"
            ValidAudience = config["Jwt:School:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(config["Jwt:School:Key"]!)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    })
    .AddJwtBearer("PlatformScheme", opts =>
    {
        opts.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = config["Jwt:Platform:Issuer"],        // "soma-platform"
            ValidAudience = config["Jwt:Platform:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(config["Jwt:Platform:Key"]!)),   // SEPARATE KEY
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
```

**Critical rules:**

- The two JWT signing keys are **different** and stored as separate secrets.
- The issuers are different (`soma-school` vs `soma-platform`).
- A school JWT cannot validate against `PlatformScheme` and vice versa — token theft from one tier does not compromise the other.
- Controllers explicitly declare which scheme they accept. **There is no default scheme** — make it explicit on every controller.

```csharp
[ApiController]
[Route("students")]
[Authorize(AuthenticationSchemes = "SchoolScheme")]   // school dashboard endpoints
public class StudentsController : ControllerBase { }

[ApiController]
[Route("platform/schools")]
[Authorize(AuthenticationSchemes = "PlatformScheme")] // platform admin endpoints
public class PlatformSchoolsController : ControllerBase { }
```

### Two RBAC tiers

**Platform tier** (admin.soma.co.ke — your team only):

5 platform roles: `super_admin`, `support_agent`, `billing_manager`, `technical_admin`, `content_manager`.
Stored in `platform_users` + `platform_roles` + `platform_permissions` tables (entirely separate from school RBAC).

**School tier** (school dashboards):

10 system roles, all with `SchoolId = NULL` (shared across schools):

| Slug | Description |
|---|---|
| `school_owner` | Founder/director — has all permissions |
| `principal` | Head of school |
| `deputy_principal` | Second in command |
| `head_of_department` | HOD for a subject area |
| `class_teacher` | Owns a class — sees only their class |
| `subject_teacher` | Teaches a subject — sees only their classes |
| `bursar` | Finance — fees, statements, M-Pesa |
| `receptionist` | Front desk — student check-in, visitors |
| `parent` | Sees only their children |
| `student` | Sees only own record |

**Custom roles** live in the same `roles` table with `SchoolId` set to the school's UUID. They are scoped per school and never visible to other schools.

### Permission resolution flow

Permissions are resolved **once at login** and embedded in the JWT. Zero DB queries per request.

```
1. User submits credentials → IdentityService.Login(email, password, subdomain)
2. Verify password → user authenticated
3. Look up active school_membership for (userId, schoolId)
4. Resolve permissions:
     base = role.Permissions (role_permissions table)
     + school_role_overrides (per-school adjustments to system roles)
     + user_permission_overrides (per-user grants/denials)
5. Resolve features:
     features = SubscriptionTier.Features for the school
6. Issue JWT with claims:
     sub:         userId
     school_id:   schoolId
     role_id:     roleId
     membership_id: membershipId
     permissions: ["students.read", "students.write", "fees.read", ...]
     features:    ["feature:students", "feature:fees", "feature:analytics", ...]
     scope:       "class:abc-123,subject:math" (optional — for class_teacher/subject_teacher)
7. Return access token (15 min) + refresh token (7 days, school-scoped)
```

### JWT claim shapes

```json
{
  "sub": "u_01h8x...",
  "school_id": "s_01h8x...",
  "role_id": "r_01h8x...",
  "role_slug": "class_teacher",
  "membership_id": "m_01h8x...",
  "permissions": ["students.read", "students.write", "attendance.write", "marks.write"],
  "features": ["feature:students", "feature:fees", "feature:academics", "feature:attendance"],
  "scope": "class:abc-123",
  "iss": "soma-school",
  "aud": "soma-school-dashboard",
  "exp": 1799999999,
  "iat": 1799998099
}
```

### Authorization policies

Register **one policy per permission code** and **one policy per feature**. Auto-generated at startup from a const class:

```csharp
public static class SomaPermissions
{
    public const string StudentsRead    = "students.read";
    public const string StudentsWrite   = "students.write";
    public const string StudentsDelete  = "students.delete";
    public const string FeesRead        = "fees.read";
    public const string FeesWrite       = "fees.write";
    public const string MpesaInitiate   = "fees.mpesa.initiate";
    public const string MarksWrite      = "marks.write";
    public const string ReportCardsGenerate = "report_cards.generate";
    public const string AnalyticsRead   = "analytics.read";
    public const string AuditRead       = "audit.read";
    public const string SettingsWrite   = "settings.write";
    public const string UsersInvite     = "users.invite";
    // ... full list lives here
}

public static class SomaFeatures
{
    public const string Students        = "feature:students";
    public const string Fees            = "feature:fees";
    public const string Academics       = "feature:academics";
    public const string Attendance      = "feature:attendance";
    public const string Timetable       = "feature:timetable";
    public const string Reports         = "feature:reports";
    public const string Communications  = "feature:communications";
    public const string BulkSms         = "feature:bulk_sms";
    public const string AuditLog        = "feature:audit_log";
    public const string DataExport      = "feature:data_export";
    public const string IdCards         = "feature:id_cards";
    public const string CustomRoles     = "feature:custom_roles";
    public const string Analytics       = "feature:analytics";
    public const string WhatsApp        = "feature:whatsapp";
}
```

Registration:

```csharp
builder.Services.AddAuthorization(opts =>
{
    // Permission policies
    foreach (var permission in SomaPermissionRegistry.All)
    {
        opts.AddPolicy($"Permission:{permission}", p =>
            p.RequireAssertion(ctx =>
                ctx.User.HasClaim("permissions", permission) ||
                ctx.User.HasClaim("role_slug", "school_owner")));  // owner bypasses
    }

    // Feature policies
    foreach (var feature in SomaFeatureRegistry.All)
    {
        opts.AddPolicy($"Feature:{feature}", p =>
            p.RequireClaim("features", feature));
    }

    // Subdomain match policy
    opts.AddPolicy("SubdomainMatch", p =>
        p.AddRequirements(new SubdomainMatchRequirement()));
});
```

### Endpoint authorization — three stacked attributes

```csharp
[HttpGet]
[Authorize(Policy = "SubdomainMatch")]               // JWT school_id == subdomain school
[Authorize(Policy = "Feature:feature:students")]     // tier allows feature
[Authorize(Policy = "Permission:students.read")]     // user has permission
public async Task<PaginatedResponse<StudentListItemDto>> List(
    [FromQuery] PaginationDto pagination,
    CancellationToken ct) => await _service.ListAsync(pagination, ct);
```

Stacked `[Authorize]` policies are AND'd. All three must pass.

**Convention:** Put `[Authorize(Policy = "SubdomainMatch")]` on the controller (applies to all routes). Put `[Authorize(Policy = "Feature:...")]` on the controller if the entire controller is feature-gated. Put `[Authorize(Policy = "Permission:...")]` on the specific endpoint.

### Subdomain match handler

```csharp
public class SubdomainMatchRequirement : IAuthorizationRequirement { }

public class SubdomainMatchHandler : AuthorizationHandler<SubdomainMatchRequirement>
{
    private readonly IHttpContextAccessor _http;

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, SubdomainMatchRequirement requirement)
    {
        var school = _http.HttpContext?.Items["CurrentSchool"] as ResolvedSchool;
        var jwtSchool = context.User.FindFirstValue("school_id");

        if (school is not null && jwtSchool == school.Id.ToString())
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
```

### Feature failures → 402 with upgrade hint

Default behaviour when a `Feature:...` policy fails is 403. We override to return 402 Payment Required with a header:

```csharp
public class FeatureAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(
        RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
        PolicyAuthorizationResult result)
    {
        if (result.Forbidden &&
            policy.Requirements.OfType<ClaimsAuthorizationRequirement>()
                  .Any(r => r.ClaimType == "features"))
        {
            var feature = policy.Requirements.OfType<ClaimsAuthorizationRequirement>()
                .First(r => r.ClaimType == "features").AllowedValues!.First();

            context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
            context.Response.Headers["X-Upgrade-Feature"] = feature;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "feature_not_available",
                feature,
                upgrade_url = "/upgrade"
            });
            return;
        }

        await _default.HandleAsync(next, context, policy, result);
    }
}
```

Frontend interceptor catches 402 and redirects to `/upgrade?feature=xxx`.

### Permission resolver service

```csharp
public interface IPermissionResolver
{
    Task<ResolvedPermissions> ResolveForLoginAsync(Guid userId, Guid schoolId, CancellationToken ct);
}

public record ResolvedPermissions(
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> Features,
    string? Scope);   // e.g. "class:abc-123" for class_teacher
```

Implementation steps:

1. Load `SchoolMembership` (user + role + scope).
2. Load `role.Permissions` (system role or custom role).
3. Apply `school_role_overrides` if any (per-school deltas).
4. Apply `user_permission_overrides` if any (per-user deltas).
5. Load `SchoolSubscription.Tier.Features` for the school.
6. Return resolved set.

### Force refresh flag (Redis)

If permissions change (role assignment, tier change, permission override), set:

```
SET force_refresh:{userId}:{schoolId} 1 EX 86400
```

A lightweight middleware checks this flag on each request:

```csharp
public class ForceRefreshMiddleware
{
    public async Task Invoke(HttpContext context, IConnectionMultiplexer redis)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            await _next(context);
            return;
        }

        var userId = context.User.FindFirstValue("sub");
        var schoolId = context.User.FindFirstValue("school_id");
        if (userId is null || schoolId is null) { await _next(context); return; }

        var db = redis.GetDatabase();
        var flag = await db.KeyExistsAsync($"force_refresh:{userId}:{schoolId}");
        if (flag)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers["X-Token-Refresh-Required"] = "true";
            await context.Response.WriteAsJsonAsync(new { error = "token_refresh_required" });
            return;
        }

        await _next(context);
    }
}
```

Frontend interceptor catches `X-Token-Refresh-Required: true` and silently calls `/auth/refresh` before retrying.

### Refresh tokens

- **Access token:** 15 minutes, JWT
- **Refresh token:** 7 days, opaque (32-byte random, stored hashed in `refresh_tokens` table)
- Rotated on every use — old token invalidated when new one issued
- Bound to (user, school) — switching schools issues a new pair
- Revoked on password change, role removal, school suspension, manual logout

### School switching

A user may have memberships in multiple schools (e.g. parent with kids in two schools, teacher who moonlights). The UI shows a switcher; switching calls:

```
POST /auth/switch-school
Body: { schoolId: "..." }
Auth: SchoolScheme JWT (any active membership)

→ Validates user has an active membership for that school
→ Issues a NEW access token + refresh token for the target school
→ Old tokens are revoked
```

This is the only way the JWT's `school_id` can change.

### Impersonation (platform → school)

Super admin can impersonate a school user for support purposes. Strict rules:

- **15-minute** impersonation tokens, non-refreshable
- JWT contains both `sub` (impersonated user) and `impersonated_by` (platform user ID) claims
- Every request during impersonation is audit-logged with `actor_type = impersonation`
- The school UI displays a **persistent banner** when an impersonation session is active
- School owner receives an in-app notification + email after every impersonation session ends
- School-level setting: "Require approval before platform staff can access our account" (default: false; recommended: true for Pro tier)
---

## 7. EF Core & Database

### DbContext design

Two DbContexts, separate connection strings, separate Postgres roles:

| DbContext | Connection role | Tenant filter | Used by |
|---|---|---|---|
| `SomaDbContext` | `soma_app` (RLS subject) | Yes (ITenantScoped) | School-scheme endpoints, school-scoped jobs |
| `PlatformDbContext` | `soma_platform` (RLS bypass) | No | Platform-scheme endpoints, cross-school jobs |

Migration role `soma_admin` is used only by `dotnet ef database update` and CI — never at runtime.

### SomaDbContext skeleton

```csharp
public class SomaDbContext : DbContext
{
    private readonly ICurrentSchool _currentSchool;
    private readonly IAuditInterceptor _auditInterceptor;

    public SomaDbContext(
        DbContextOptions<SomaDbContext> options,
        ICurrentSchool currentSchool,
        IAuditInterceptor auditInterceptor) : base(options)
    {
        _currentSchool = currentSchool;
        _auditInterceptor = auditInterceptor;
    }

    // DbSets — one per entity, owned by the module that defines it
    public DbSet<School> Schools => Set<School>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<SchoolMembership> SchoolMemberships => Set<SchoolMembership>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Guardian> Guardians => Set<Guardian>();
    public DbSet<Class> Classes => Set<Class>();
    // ... etc

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Apply all IEntityTypeConfiguration<T> from all module assemblies
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(StudentConfiguration).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FeeStructureConfiguration).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ExamConfiguration).Assembly);
        // ... etc

        // Apply tenant query filter automatically to all ITenantScoped entities
        ApplyTenantFilters(modelBuilder);

        // Apply soft-delete filter to all ISoftDeletable entities
        ApplySoftDeleteFilters(modelBuilder);

        // Naming convention: PascalCase entities/properties → snake_case tables/columns
        modelBuilder.UseSnakeCaseNamingConvention();
    }
}
```

### Entity conventions

Every entity follows the same shape:

```csharp
namespace Soma.Modules.Students.Entities;

public class Student : ITenantScoped, IAuditable, ISoftDeletable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }                  // ITenantScoped
    public string AdmissionNumber { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? MiddleName { get; set; }
    public DateOnly DateOfBirth { get; set; }
    public Gender Gender { get; set; }                  // enum
    public StudentStatus Status { get; set; }           // Active, Graduated, Transferred, Suspended
    public Guid? CurrentClassId { get; set; }
    public string? PhotoUrl { get; set; }

    // Audit fields (IAuditable)
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    // Soft delete (ISoftDeletable)
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public byte[] RowVersion { get; set; } = null!;     // concurrency

    // Navigation properties
    public School School { get; set; } = null!;
    public Class? CurrentClass { get; set; }
    public ICollection<Guardian> Guardians { get; set; } = new List<Guardian>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
```

**Rules:**

- IDs are `Guid` (UUID v7 generated by application via `Guid.CreateVersion7()` in .NET 9, or `UuidCreator.NewTimeOrderedKey()` from the `UUIDNext` NuGet for .NET 8). UUID v7 is sortable by time — helpful for indexing.
- Strings default to non-null with `= null!` (configured `required` in EF), `string?` for nullable.
- Money uses `decimal` (never `double`/`float`).
- Dates use `DateOnly` for dates without time, `DateTimeOffset` for timestamps (always UTC, never `DateTime`).
- Enums stored as strings via `.HasConversion<string>()` (more readable in DB, safe across enum reordering).
- All entities have `RowVersion` (`xmin` for Postgres) for optimistic concurrency.

### IEntityTypeConfiguration pattern

Each entity has a corresponding configuration class. The module owns it.

```csharp
namespace Soma.Modules.Students.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> b)
    {
        b.ToTable("students");

        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);

        b.Property(x => x.AdmissionNumber).HasMaxLength(50).IsRequired();
        b.HasIndex(x => new { x.SchoolId, x.AdmissionNumber }).IsUnique();

        b.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        b.Property(x => x.MiddleName).HasMaxLength(100);

        b.Property(x => x.Gender).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);

        b.Property(x => x.PhotoUrl).HasMaxLength(500);

        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasOne(x => x.School)
            .WithMany()
            .HasForeignKey(x => x.SchoolId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.CurrentClass)
            .WithMany()
            .HasForeignKey(x => x.CurrentClassId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
```

### Marker interfaces

```csharp
// Soma.Common.Abstractions
public interface ITenantScoped { Guid SchoolId { get; } }
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; set; }
    Guid? CreatedBy { get; set; }
    DateTimeOffset? UpdatedAt { get; set; }
    Guid? UpdatedBy { get; set; }
}
public interface ISoftDeletable
{
    DateTimeOffset? DeletedAt { get; set; }
    Guid? DeletedBy { get; set; }
}
```

### Interceptors

**`AuditInterceptor`** — automatically fills `CreatedAt/By` and `UpdatedAt/By` from `ICurrentUser`. Runs on `SavingChangesAsync`.

```csharp
public class AuditInterceptor : SaveChangesInterceptor
{
    private readonly ICurrentUser _user;
    private readonly IClock _clock;

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        var context = eventData.Context;
        if (context is null) return result;

        var now = _clock.UtcNow;
        var userId = _user.IsAuthenticated ? _user.Id : (Guid?)null;

        foreach (var entry in context.ChangeTracker.Entries<IAuditable>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.CreatedBy = userId;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Entity.UpdatedBy = userId;
            }
        }

        return result;
    }
}
```

**`SoftDeleteInterceptor`** — converts `Remove()` on `ISoftDeletable` entities to `Modified` with `DeletedAt` set.

```csharp
public class SoftDeleteInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        var context = eventData.Context;
        if (context is null) return ValueTask.FromResult(result);

        foreach (var entry in context.ChangeTracker.Entries<ISoftDeletable>())
        {
            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Entity.DeletedAt = DateTimeOffset.UtcNow;
                // DeletedBy set similarly
            }
        }
        return ValueTask.FromResult(result);
    }
}
```

**`AuditLogInterceptor`** — separate, writes detailed `audit_logs` entries with before/after snapshots. See §15.

**`TenantSessionInterceptor`** — sets `app.current_school_id` Postgres session var. See §5.

### Soft delete vs hard delete

**Soft delete:**
- `Student.Status = Transferred` (preserve academic history)
- `Fee.Status = Cancelled` (preserve audit trail)
- `User` deactivation (preserve who-did-what)
- Anything with regulatory/audit value

**Hard delete:**
- Draft entities never published
- Notification records older than retention window (90 days)
- File upload metadata for files that failed to upload

When in doubt, soft delete. KDPA 2019 right-to-erasure is handled via a separate, audited "erase personal data" workflow that overwrites PII fields with placeholders while preserving the record.

### Migrations

```bash
# Generate
dotnet ef migrations add AddStudentsTable --project src/Soma.Infrastructure --startup-project src/Soma.Api

# Apply (dev)
dotnet ef database update --project src/Soma.Infrastructure --startup-project src/Soma.Api

# Generate SQL script (for prod review)
dotnet ef migrations script --project src/Soma.Infrastructure --startup-project src/Soma.Api --idempotent --output migration.sql
```

**Production migration policy:**

- Never auto-apply migrations on app startup. Run `dotnet ef migrations script` → reviewed SQL → applied via CI step or manually with `psql`.
- Migrations are **forward-only** in production. Roll-forward fixes, never `Remove-Migration` once deployed.
- RLS policies are created in separate migrations from table changes (easier to review).
- Index changes flagged for review — large tables may need `CREATE INDEX CONCURRENTLY`.

### Connection strings

```json
{
  "ConnectionStrings": {
    "Soma":         "Host=localhost;Database=soma;Username=soma_app;Password=...;",
    "SomaPlatform": "Host=localhost;Database=soma;Username=soma_platform;Password=...;",
    "SomaMigrations":"Host=localhost;Database=soma;Username=soma_admin;Password=...;"
  }
}
```

In production, these come from environment variables / secrets manager — never committed.

### Pooled DbContext

```csharp
builder.Services.AddDbContextPool<SomaDbContext>((sp, opts) =>
{
    opts.UseNpgsql(config.GetConnectionString("Soma"),
        npg => npg.MigrationsAssembly("Soma.Infrastructure"));
    opts.AddInterceptors(
        sp.GetRequiredService<AuditInterceptor>(),
        sp.GetRequiredService<SoftDeleteInterceptor>(),
        sp.GetRequiredService<AuditLogInterceptor>(),
        sp.GetRequiredService<TenantSessionInterceptor>());
});
```

Pooled DbContext is faster but **does not allow injecting scoped dependencies into the DbContext constructor directly**. Workaround: inject `IServiceProvider` and resolve scoped services on demand, OR (preferred) inject the `ICurrentSchool` holder which is itself scoped but accessed indirectly via `IHttpContextAccessor`.

### Critical Prisma → EF Core mapping

If migrating from the v44.0 NestJS prompt, these patterns map as follows:

| Prisma | EF Core |
|---|---|
| `@@unique([studentId, examId])` | `b.HasIndex(x => new { x.StudentId, x.ExamId }).IsUnique()` |
| `@relation("Name", ...)` (named back-relations) | Just configure `HasOne().WithMany()` — no naming required |
| `findUniqueOrThrow` | `FirstAsync()` (throws if not found) or custom `FirstOrThrowAsync()` extension |
| `upsert` | EF has no native upsert; use `FirstOrDefaultAsync` then add or update |
| `PartialType(CreateDto)` | Define a separate `UpdateXDto` record; no language-level partial type |
| Compound unique upsert with `null` | Same problem in EF — use `FirstOrDefaultAsync` + branch |
| `prisma migrate dev` | `dotnet ef migrations add` + `dotnet ef database update` |
---

## 8. Module Template

**Every feature module must follow this template exactly.** The Students module is the reference implementation. When generating a new module, copy this structure and adapt only the entity-specific parts.

### Module folder skeleton (reminder)

```
Soma.Modules.Students/
├── StudentsModule.cs
├── Controllers/StudentsController.cs
├── Services/IStudentService.cs
├── Services/StudentService.cs
├── Dtos/CreateStudentDto.cs
├── Dtos/UpdateStudentDto.cs
├── Dtos/StudentResponseDto.cs
├── Dtos/StudentListItemDto.cs
├── Entities/Student.cs
├── Configurations/StudentConfiguration.cs
├── Validators/CreateStudentDtoValidator.cs
├── Validators/UpdateStudentDtoValidator.cs
└── Permissions/StudentsPermissions.cs
```

### Module registration

```csharp
// Soma.Modules.Students/StudentsModule.cs
namespace Soma.Modules.Students;

public static class StudentsModule
{
    public static IServiceCollection AddStudentsModule(this IServiceCollection services)
    {
        services.AddScoped<IStudentService, StudentService>();
        services.AddValidatorsFromAssemblyContaining<CreateStudentDtoValidator>();
        return services;
    }
}
```

### Permissions class

```csharp
// Soma.Modules.Students/Permissions/StudentsPermissions.cs
namespace Soma.Modules.Students.Permissions;

public static class StudentsPermissions
{
    public const string Read   = "students.read";
    public const string Write  = "students.write";
    public const string Delete = "students.delete";
    public const string Import = "students.import";
    public const string Export = "students.export";

    public static IEnumerable<string> All =>
        [Read, Write, Delete, Import, Export];
}
```

Registered with the central `SomaPermissionRegistry` (used to generate auth policies at startup).

### Controller — HTTP only, no logic

```csharp
namespace Soma.Modules.Students.Controllers;

[ApiController]
[Route("students")]
[Authorize(AuthenticationSchemes = "SchoolScheme", Policy = "SubdomainMatch")]
[Authorize(Policy = $"Feature:{SomaFeatures.Students}")]
public class StudentsController : ControllerBase
{
    private readonly IStudentService _service;

    public StudentsController(IStudentService service) => _service = service;

    [HttpGet]
    [Authorize(Policy = $"Permission:{StudentsPermissions.Read}")]
    public Task<PaginatedResponse<StudentListItemDto>> List(
        [FromQuery] PaginationDto pagination,
        [FromQuery] string? search,
        [FromQuery] Guid? classId,
        CancellationToken ct)
        => _service.ListAsync(pagination, search, classId, ct);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = $"Permission:{StudentsPermissions.Read}")]
    public Task<StudentResponseDto> Get(Guid id, CancellationToken ct)
        => _service.GetAsync(id, ct);

    [HttpPost]
    [Authorize(Policy = $"Permission:{StudentsPermissions.Write}")]
    public async Task<ActionResult<StudentResponseDto>> Create(
        [FromBody] CreateStudentDto dto, CancellationToken ct)
    {
        var created = await _service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = $"Permission:{StudentsPermissions.Write}")]
    public Task<StudentResponseDto> Update(
        Guid id, [FromBody] UpdateStudentDto dto, CancellationToken ct)
        => _service.UpdateAsync(id, dto, ct);

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = $"Permission:{StudentsPermissions.Delete}")]
    public async Task<IActionResult> Transfer(Guid id, CancellationToken ct)
    {
        await _service.TransferAsync(id, ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/photo")]
    [Authorize(Policy = $"Permission:{StudentsPermissions.Write}")]
    public Task<StudentResponseDto> UploadPhoto(
        Guid id, IFormFile file, CancellationToken ct)
        => _service.UploadPhotoAsync(id, file, ct);

    // The 'me' route must be declared BEFORE any {id:guid} variant
    // — NestJS positional matching trap doesn't apply here because of route constraints,
    //   but as a defensive convention, keep specific routes above parametric ones.
}
```

**Controller rules:**
- No business logic. No DbContext access. No try/catch (use global exception middleware).
- Each action is one line or close to it — call the service, return.
- Cancellation tokens always passed through.
- No `[FromRoute]` decoration — route constraints (`{id:guid}`) handle it.
- `ProducesResponseType` attributes added via a convention or Swagger filter, not inline.

### Service interface

```csharp
namespace Soma.Modules.Students.Services;

public interface IStudentService
{
    Task<PaginatedResponse<StudentListItemDto>> ListAsync(
        PaginationDto pagination, string? search, Guid? classId, CancellationToken ct);

    Task<StudentResponseDto> GetAsync(Guid id, CancellationToken ct);

    Task<StudentResponseDto> CreateAsync(CreateStudentDto dto, CancellationToken ct);

    Task<StudentResponseDto> UpdateAsync(Guid id, UpdateStudentDto dto, CancellationToken ct);

    Task TransferAsync(Guid id, CancellationToken ct);

    Task<StudentResponseDto> UploadPhotoAsync(Guid id, IFormFile file, CancellationToken ct);
}
```

### Service implementation — all business logic + Prisma EF Core queries

```csharp
namespace Soma.Modules.Students.Services;

public class StudentService : IStudentService
{
    private readonly SomaDbContext _db;
    private readonly ICurrentUser _user;
    private readonly ICurrentSchool _school;
    private readonly IStorageService _storage;
    private readonly IAuditService _audit;
    private readonly ILogger<StudentService> _logger;

    public StudentService(
        SomaDbContext db, ICurrentUser user, ICurrentSchool school,
        IStorageService storage, IAuditService audit, ILogger<StudentService> logger)
    {
        _db = db; _user = user; _school = school;
        _storage = storage; _audit = audit; _logger = logger;
    }

    public async Task<PaginatedResponse<StudentListItemDto>> ListAsync(
        PaginationDto pagination, string? search, Guid? classId, CancellationToken ct)
    {
        var q = _db.Students.AsNoTracking();   // tenant filter auto-applied

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(x =>
                EF.Functions.ILike(x.FirstName, $"%{s}%") ||
                EF.Functions.ILike(x.LastName, $"%{s}%") ||
                EF.Functions.ILike(x.AdmissionNumber, $"%{s}%"));
        }

        if (classId is not null)
            q = q.Where(x => x.CurrentClassId == classId);

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
            .Skip((pagination.Page - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(x => StudentListItemDto.From(x))
            .ToListAsync(ct);

        return new PaginatedResponse<StudentListItemDto>(items, total, pagination.Page, pagination.PageSize);
    }

    public async Task<StudentResponseDto> GetAsync(Guid id, CancellationToken ct)
    {
        var student = await _db.Students
            .AsNoTracking()
            .Include(x => x.CurrentClass)
            .Include(x => x.Guardians)
            .FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("student");

        return StudentResponseDto.From(student);
    }

    public async Task<StudentResponseDto> CreateAsync(CreateStudentDto dto, CancellationToken ct)
    {
        // Admission number uniqueness per school
        var exists = await _db.Students
            .AnyAsync(x => x.AdmissionNumber == dto.AdmissionNumber, ct);
        if (exists)
            throw new ConflictException("admission_number_taken");

        var student = new Student
        {
            Id = UuidV7.New(),
            SchoolId = _school.Id,                   // explicit, even though filter would catch wrong value
            AdmissionNumber = dto.AdmissionNumber,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            MiddleName = dto.MiddleName,
            DateOfBirth = dto.DateOfBirth,
            Gender = dto.Gender,
            Status = StudentStatus.Active,
            CurrentClassId = dto.CurrentClassId,
        };

        _db.Students.Add(student);
        await _db.SaveChangesAsync(ct);     // AuditInterceptor sets CreatedAt/By

        await _audit.LogAsync(
            entityType: "Student",
            entityId: student.Id,
            action: AuditAction.Create,
            newValue: student,
            ct);

        _logger.LogInformation("Student created {StudentId} in school {SchoolId}", student.Id, _school.Id);

        return StudentResponseDto.From(student);
    }

    public async Task<StudentResponseDto> UpdateAsync(Guid id, UpdateStudentDto dto, CancellationToken ct)
    {
        var student = await _db.Students.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("student");

        var snapshot = student.Clone();   // for audit before/after

        if (dto.FirstName is not null) student.FirstName = dto.FirstName;
        if (dto.LastName is not null) student.LastName = dto.LastName;
        if (dto.MiddleName is not null) student.MiddleName = dto.MiddleName;
        if (dto.DateOfBirth is not null) student.DateOfBirth = dto.DateOfBirth.Value;
        if (dto.Gender is not null) student.Gender = dto.Gender.Value;
        if (dto.CurrentClassId is not null) student.CurrentClassId = dto.CurrentClassId;

        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: "Student",
            entityId: student.Id,
            action: AuditAction.Update,
            oldValue: snapshot,
            newValue: student,
            ct);

        return StudentResponseDto.From(student);
    }

    public async Task TransferAsync(Guid id, CancellationToken ct)
    {
        var student = await _db.Students.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("student");

        if (student.Status == StudentStatus.Transferred)
            return;   // idempotent

        var snapshot = student.Clone();
        student.Status = StudentStatus.Transferred;

        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("Student", student.Id, AuditAction.Transfer, snapshot, student, ct);
    }

    public async Task<StudentResponseDto> UploadPhotoAsync(Guid id, IFormFile file, CancellationToken ct)
    {
        var student = await _db.Students.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("student");

        // Delete old photo if any
        if (!string.IsNullOrEmpty(student.PhotoUrl))
            await _storage.DeleteByUrlAsync(student.PhotoUrl, ct);

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            throw new ValidationException("Unsupported file type");
        if (file.Length > 5 * 1024 * 1024)
            throw new ValidationException("File too large (max 5MB)");

        var key = $"students/{_school.Id}/{student.Id}{ext}";
        await using var stream = file.OpenReadStream();
        var url = await _storage.UploadAsync(key, stream, file.ContentType, ct);

        student.PhotoUrl = url;
        await _db.SaveChangesAsync(ct);

        return StudentResponseDto.From(student);
    }
}
```

**Service rules:**
- All DB access, all business logic, all external service calls live here.
- Always return DTOs, never entities.
- `AsNoTracking()` for reads, tracking enabled for writes.
- `findUniqueOrThrow` pattern → `FirstOrDefaultAsync` + `?? throw new NotFoundException(...)`.
- Audit every mutation explicitly via `IAuditService.LogAsync`.
- Use `CancellationToken` on every async DB call.

### DTOs — records, immutable

```csharp
// Create — required fields, no Id, no audit fields
namespace Soma.Modules.Students.Dtos;

public record CreateStudentDto(
    string AdmissionNumber,
    string FirstName,
    string LastName,
    string? MiddleName,
    DateOnly DateOfBirth,
    Gender Gender,
    Guid? CurrentClassId
);

// Update — all fields nullable for partial update semantics
public record UpdateStudentDto(
    string? FirstName,
    string? LastName,
    string? MiddleName,
    DateOnly? DateOfBirth,
    Gender? Gender,
    Guid? CurrentClassId
);

// Response — read shape
public record StudentResponseDto(
    Guid Id,
    string AdmissionNumber,
    string FirstName,
    string LastName,
    string? MiddleName,
    DateOnly DateOfBirth,
    Gender Gender,
    StudentStatus Status,
    Guid? CurrentClassId,
    string? CurrentClassName,
    string? PhotoUrl,
    DateTimeOffset CreatedAt
)
{
    public static StudentResponseDto From(Student s) => new(
        s.Id, s.AdmissionNumber, s.FirstName, s.LastName, s.MiddleName,
        s.DateOfBirth, s.Gender, s.Status,
        s.CurrentClassId, s.CurrentClass?.Name,
        s.PhotoUrl, s.CreatedAt);
}

// List item — smaller shape for list views
public record StudentListItemDto(
    Guid Id,
    string AdmissionNumber,
    string FullName,
    Guid? CurrentClassId,
    StudentStatus Status,
    string? PhotoUrl
)
{
    public static StudentListItemDto From(Student s) => new(
        s.Id, s.AdmissionNumber,
        $"{s.FirstName} {s.LastName}".Trim(),
        s.CurrentClassId, s.Status, s.PhotoUrl);
}
```

**DTO rules:**
- Always records (immutable, value equality).
- `Create*Dto` — all required fields non-null; no `Id`; no audit fields.
- `Update*Dto` — every field nullable (partial update).
- `*ResponseDto` — read shape with a static `From(entity)` factory. Never expose entities.
- `*ListItemDto` — slim shape for paginated lists (don't load all fields when a list view doesn't need them).
- Mapping is manual via `From()` — no AutoMapper.

### Validators — FluentValidation

```csharp
namespace Soma.Modules.Students.Validators;

public class CreateStudentDtoValidator : AbstractValidator<CreateStudentDto>
{
    public CreateStudentDtoValidator()
    {
        RuleFor(x => x.AdmissionNumber)
            .NotEmpty().MaximumLength(50)
            .Matches(@"^[A-Z0-9\-/]+$").WithMessage("Invalid admission number format");

        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MiddleName).MaximumLength(100);

        RuleFor(x => x.DateOfBirth)
            .NotEmpty()
            .LessThan(DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-2)))
                .WithMessage("Student must be at least 2 years old")
            .GreaterThan(DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-30)))
                .WithMessage("Date of birth seems implausible");

        RuleFor(x => x.Gender).IsInEnum();
    }
}
```

Wired into the pipeline by `AddValidatorsFromAssemblyContaining` (in `StudentsModule.cs`) + a global validation filter or `[FluentValidation]` middleware that returns 400 with ProblemDetails on failure.

### Pagination DTO (shared, in Soma.Common)

```csharp
namespace Soma.Common.Dtos;

public record PaginationDto
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;

    public int Skip => (Page - 1) * PageSize;
}

public record PaginatedResponse<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Page,
    int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(Total / (double)PageSize);
    public bool HasNext => Page < TotalPages;
    public bool HasPrev => Page > 1;
}
```

### Module wiring summary

When adding a new module:

1. Create `Soma.Modules.{Name}` project, reference `Soma.Common` and `Soma.Infrastructure`.
2. Add entity classes implementing `ITenantScoped`, `IAuditable`, `ISoftDeletable` as appropriate.
3. Add `IEntityTypeConfiguration` for each entity.
4. Add `DbSet<T>` properties to `SomaDbContext`.
5. Add DTOs (Create, Update, Response, ListItem) as records.
6. Add FluentValidation validators for Create and Update DTOs.
7. Define permission constants in `{Name}Permissions.cs` — register with `SomaPermissionRegistry`.
8. Add service interface + implementation.
9. Add controller with stacked `[Authorize]` policies.
10. Add `{Name}Module.cs` with `Add{Name}Module(IServiceCollection)`.
11. Call `.Add{Name}Module()` in `Program.cs`.
12. Add migration: `dotnet ef migrations add Add{Name}Tables`.
13. Add RLS policies migration for new tenant tables.
14. Add integration tests (tenant isolation, happy path, 404, 403/402 cases).
---

## 9. Background Jobs (Hangfire)

### Why Hangfire (not Quartz, not native BackgroundService)

- Persists jobs in **PostgreSQL** — no Redis dependency for queues
- Dashboard out of the box (`/hangfire` — platform-admin protected)
- Retries, scheduling, recurring jobs, delayed jobs — all built in
- Survives app restarts (durable queue)
- Free for commercial use

### Setup

```csharp
// Program.cs
builder.Services.AddHangfire(c => c
    .UsePostgreSqlStorage(opts => opts.UseNpgsqlConnection(connStr))
    .UseSerilogLogProvider()
    .UseRecommendedSerializerSettings());

builder.Services.AddHangfireServer(opts =>
{
    opts.WorkerCount = Environment.ProcessorCount * 2;
    opts.Queues = ["critical", "default", "pdf", "sms", "email", "low"];
});

// Dashboard — platform admin only
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = [new PlatformAdminDashboardAuthorizationFilter()]
});
```

### Queue conventions

| Queue | Use for | SLA |
|---|---|---|
| `critical` | M-Pesa callbacks, payment reconciliation | < 5s |
| `default` | General async work | < 30s |
| `pdf` | Report cards, fee statements, ID cards | < 2min |
| `sms` | Bulk SMS sends | < 5min |
| `email` | Transactional + bulk emails | < 1min |
| `low` | Analytics rollups, cleanup, archival | < 1hr |

### Job class pattern

Every background job follows the same shape: a class with an injected dependency, one `ExecuteAsync` method, idempotent by design.

```csharp
namespace Soma.Modules.ReportCards.Jobs;

public class GenerateReportCardJob
{
    private readonly SomaDbContext _db;
    private readonly IReportCardPdfService _pdf;
    private readonly IStorageService _storage;
    private readonly ILogger<GenerateReportCardJob> _logger;

    public GenerateReportCardJob(
        SomaDbContext db, IReportCardPdfService pdf,
        IStorageService storage, ILogger<GenerateReportCardJob> logger)
    {
        _db = db; _pdf = pdf; _storage = storage; _logger = logger;
    }

    [Queue("pdf")]
    [AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 30, 120, 300 })]
    public async Task ExecuteAsync(Guid schoolId, Guid examId, Guid studentId, CancellationToken ct)
    {
        // Critical: jobs run OUTSIDE an HTTP request, so ICurrentSchool is not set.
        // Set it manually for this scope:
        using var schoolScope = _currentSchoolHolder.SetScope(schoolId);

        var existing = await _db.ReportCards
            .IgnoreQueryFilters()   // we're setting tenancy manually
            .FirstOrDefaultAsync(r => r.ExamId == examId && r.StudentId == studentId, ct);

        // Idempotency — if already generated and not stale, skip
        if (existing is not null && existing.Status == ReportCardStatus.Ready &&
            existing.GeneratedAt > DateTimeOffset.UtcNow.AddMinutes(-5))
        {
            _logger.LogInformation("Report card already generated for {StudentId}/{ExamId}", studentId, examId);
            return;
        }

        var data = await LoadDataAsync(schoolId, examId, studentId, ct);
        var pdfBytes = await _pdf.RenderAsync(data, ct);

        var key = $"report-cards/{schoolId}/{examId}/{studentId}.pdf";
        var url = await _storage.UploadAsync(key, new MemoryStream(pdfBytes), "application/pdf", ct);

        if (existing is null)
        {
            _db.ReportCards.Add(new ReportCard
            {
                Id = UuidV7.New(),
                SchoolId = schoolId,
                ExamId = examId,
                StudentId = studentId,
                PdfUrl = url,
                Status = ReportCardStatus.Ready,
                GeneratedAt = DateTimeOffset.UtcNow
            });
        }
        else
        {
            existing.PdfUrl = url;
            existing.Status = ReportCardStatus.Ready;
            existing.GeneratedAt = DateTimeOffset.UtcNow;
        }

        await _db.SaveChangesAsync(ct);
    }
}
```

### Enqueueing jobs

From a service:

```csharp
public class ExamService
{
    private readonly IBackgroundJobClient _jobs;

    public async Task PublishResultsAsync(Guid examId, CancellationToken ct)
    {
        // ... mark exam as published ...

        var studentIds = await _db.ExamResults
            .Where(r => r.ExamId == examId)
            .Select(r => r.StudentId)
            .Distinct()
            .ToListAsync(ct);

        foreach (var studentId in studentIds)
        {
            _jobs.Enqueue<GenerateReportCardJob>(j =>
                j.ExecuteAsync(_school.Id, examId, studentId, CancellationToken.None));
        }
    }
}
```

### Recurring jobs

Registered at startup via `IRecurringJobManager`. Each recurring job is platform-wide (cross-school).

```csharp
// Soma.Infrastructure/BackgroundJobs/RecurringJobsConfig.cs
public static class RecurringJobsConfig
{
    public static void Register(IRecurringJobManager mgr)
    {
        // Every hour: reconcile M-Pesa unmatched payments
        mgr.AddOrUpdate<ReconcileMpesaPaymentsJob>(
            "reconcile-mpesa-payments",
            j => j.ExecuteAsync(CancellationToken.None),
            "0 * * * *",       // hourly
            new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Nairobi") });

        // Daily 02:00 EAT: subscription renewal check
        mgr.AddOrUpdate<ProcessSubscriptionRenewalsJob>(
            "subscription-renewals",
            j => j.ExecuteAsync(CancellationToken.None),
            "0 2 * * *",
            new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Nairobi") });

        // Daily 03:00 EAT: cleanup old notifications
        mgr.AddOrUpdate<CleanupOldNotificationsJob>(
            "cleanup-notifications",
            j => j.ExecuteAsync(CancellationToken.None),
            "0 3 * * *",
            new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Nairobi") });

        // Daily 05:00 EAT: send fee reminders
        mgr.AddOrUpdate<SendFeeRemindersJob>(
            "fee-reminders",
            j => j.ExecuteAsync(CancellationToken.None),
            "0 5 * * *",
            new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Nairobi") });
    }
}
```

**Rules:**
- Always specify `TimeZone = Africa/Nairobi` (EAT, UTC+3, no DST). Hangfire defaults to UTC.
- Cross-school recurring jobs use `PlatformDbContext` (no tenant filter) or iterate schools explicitly.
- Idempotency: every recurring job must be safe to run twice. Use `ON CONFLICT DO NOTHING` patterns or check-then-act with row locks.

### Idempotency patterns

All jobs must be idempotent. Standard approaches:

1. **Natural uniqueness:** `INSERT ... ON CONFLICT (school_id, exam_id, student_id) DO NOTHING`
2. **Existence check:** Read first, branch.
3. **Job dedup key:** Pass a deterministic key as a Hangfire job parameter; check `processed_job_keys` table before doing work.

### Tenant context in background jobs

Jobs run **outside HTTP context** — `HttpContext` is null, `ICurrentSchool` is unset. Two patterns:

**Pattern A — explicit schoolId parameter (preferred):**

```csharp
public async Task ExecuteAsync(Guid schoolId, /* other args */, CancellationToken ct)
{
    using var scope = _schoolHolder.SetScope(schoolId);
    // EF query filter + RLS now scoped to schoolId
    // ... work ...
}
```

**Pattern B — cross-school job:**

```csharp
public async Task ExecuteAsync(CancellationToken ct)
{
    // Use PlatformDbContext to bypass filters
    var schools = await _platformDb.Schools
        .Where(s => s.Status == SchoolStatus.Active)
        .Select(s => s.Id)
        .ToListAsync(ct);

    foreach (var schoolId in schools)
    {
        using var scope = _schoolHolder.SetScope(schoolId);
        // ... per-school work using SomaDbContext (now scoped) ...
    }
}
```

**Never** read tenant-scoped data without setting the school scope first. Use `IgnoreQueryFilters()` only when explicitly cross-tenant (and log it).

### Job retry policy

Default retry: 3 attempts with exponential backoff (30s, 2min, 5min).

For high-importance jobs (M-Pesa, subscription renewals), use 5 attempts with longer backoff. Use a dead-letter pattern: after final failure, write to `failed_jobs` table for manual review.

```csharp
[AutomaticRetry(Attempts = 5, DelaysInSeconds = new[] { 60, 300, 900, 3600, 14400 })]
public async Task ExecuteAsync(...) { }
```

### Dashboard authorization

`/hangfire` must be locked to platform admins only. The dashboard authorization filter:

```csharp
public class PlatformAdminDashboardAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        if (httpContext.User.Identity?.IsAuthenticated != true) return false;

        // Must be authenticated under PlatformScheme AND have super_admin role
        var hasScheme = httpContext.User.HasClaim("scheme", "PlatformScheme");
        var role = httpContext.User.FindFirstValue("role_slug");

        return hasScheme && role is "super_admin" or "technical_admin";
    }
}
```

---

## 10. PDF Generation (QuestPDF)

QuestPDF replaces Puppeteer entirely. No Chromium in the container. ~5MB dependency vs ~300MB.

### Licence note

QuestPDF is free for **commercial use under $1M annual revenue**. Once Soma exceeds that, a paid licence is required (~$700/year/developer at current pricing — verify before launch).

### Document class pattern

Each PDF type is a class implementing `IDocument`. One class per document, lives in `Soma.Infrastructure.Pdf.{DocumentType}`.

```csharp
// Soma.Infrastructure/Pdf/ReportCards/ReportCardDocument.cs
namespace Soma.Infrastructure.Pdf.ReportCards;

public class ReportCardDocument : IDocument
{
    private readonly ReportCardData _data;

    public ReportCardDocument(ReportCardData data) => _data = data;

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"Report Card - {_data.Student.FullName} - {_data.Exam.Name}",
        Author = _data.School.Name,
        Subject = "Student Report Card",
        Language = "en-KE"
    };

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(2, Unit.Centimetre);
            page.DefaultTextStyle(x => x.FontFamily("Inter").FontSize(10).FontColor("#1f2937"));

            page.Header().Element(ComposeHeader);
            page.Content().Element(ComposeContent);
            page.Footer().Element(ComposeFooter);
        });
    }

    private void ComposeHeader(IContainer container)
    {
        container.Row(row =>
        {
            // School logo
            if (!string.IsNullOrEmpty(_data.School.LogoUrl))
            {
                row.ConstantItem(80).Image(_data.School.LogoBytes!);
            }

            row.RelativeItem().PaddingLeft(10).Column(col =>
            {
                col.Item().Text(_data.School.Name)
                    .FontSize(16).Bold().FontColor("#1D9E75");
                col.Item().Text(_data.School.Motto ?? string.Empty)
                    .FontSize(9).Italic().FontColor("#6b7280");
                col.Item().Text(_data.School.Address ?? string.Empty).FontSize(9);
                col.Item().Text($"Tel: {_data.School.Phone}  Email: {_data.School.Email}").FontSize(9);
            });
        });

        container.PaddingTop(8).LineHorizontal(1).LineColor("#1D9E75");
    }

    private void ComposeContent(IContainer container)
    {
        container.PaddingVertical(15).Column(col =>
        {
            col.Spacing(15);

            // Student info block
            col.Item().Background("#f9fafb").Padding(10).Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text(t => { t.Span("Name: ").Bold(); t.Span(_data.Student.FullName); });
                    c.Item().Text(t => { t.Span("Adm No: ").Bold(); t.Span(_data.Student.AdmissionNumber); });
                    c.Item().Text(t => { t.Span("Class: ").Bold(); t.Span(_data.Student.ClassName); });
                });
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text(t => { t.Span("Exam: ").Bold(); t.Span(_data.Exam.Name); });
                    c.Item().Text(t => { t.Span("Term: ").Bold(); t.Span(_data.Exam.Term); });
                    c.Item().Text(t => { t.Span("Year: ").Bold(); t.Span(_data.Exam.AcademicYear); });
                });
            });

            // Marks table
            col.Item().Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(3);    // Subject
                    c.RelativeColumn(2);    // Score
                    c.RelativeColumn(2);    // Grade
                    c.RelativeColumn(2);    // Position
                    c.RelativeColumn(4);    // Remarks
                });

                table.Header(h =>
                {
                    h.Cell().Background("#1D9E75").Padding(5).Text("Subject").FontColor(Colors.White).Bold();
                    h.Cell().Background("#1D9E75").Padding(5).Text("Score").FontColor(Colors.White).Bold();
                    h.Cell().Background("#1D9E75").Padding(5).Text("Grade").FontColor(Colors.White).Bold();
                    h.Cell().Background("#1D9E75").Padding(5).Text("Position").FontColor(Colors.White).Bold();
                    h.Cell().Background("#1D9E75").Padding(5).Text("Remarks").FontColor(Colors.White).Bold();
                });

                foreach (var result in _data.Results)
                {
                    table.Cell().Padding(5).Text(result.SubjectName);
                    table.Cell().Padding(5).Text(result.Score.ToString("0.0"));
                    table.Cell().Padding(5).Text(result.Grade);
                    table.Cell().Padding(5).Text(result.Position?.ToString() ?? "-");
                    table.Cell().Padding(5).Text(result.Remarks ?? "-").FontSize(9);
                }
            });

            // Summary
            col.Item().PaddingTop(10).Background("#fef3c7").Padding(10).Column(c =>
            {
                c.Item().Text(t => { t.Span("Total: ").Bold(); t.Span(_data.Summary.Total.ToString("0.0")); });
                c.Item().Text(t => { t.Span("Mean: ").Bold(); t.Span(_data.Summary.Mean.ToString("0.00")); });
                c.Item().Text(t => { t.Span("Mean Grade: ").Bold(); t.Span(_data.Summary.MeanGrade); });
                c.Item().Text(t => { t.Span("Class Position: ").Bold();
                    t.Span($"{_data.Summary.ClassPosition} of {_data.Summary.ClassSize}"); });
            });

            // Class teacher / Principal comments
            if (!string.IsNullOrEmpty(_data.Summary.ClassTeacherComment))
            {
                col.Item().PaddingTop(10).Text(t =>
                {
                    t.Span("Class Teacher: ").Bold();
                    t.Span(_data.Summary.ClassTeacherComment);
                });
            }

            if (!string.IsNullOrEmpty(_data.Summary.PrincipalComment))
            {
                col.Item().Text(t =>
                {
                    t.Span("Principal: ").Bold();
                    t.Span(_data.Summary.PrincipalComment);
                });
            }
        });
    }

    private void ComposeFooter(IContainer container)
    {
        container.AlignCenter().Text(t =>
        {
            t.Span("Generated by Soma · ").FontSize(8).FontColor("#9ca3af");
            t.Span(DateTimeOffset.UtcNow.ToString("yyyy-MM-dd HH:mm")).FontSize(8).FontColor("#9ca3af");
            t.Span($" · Page ").FontSize(8).FontColor("#9ca3af");
            t.CurrentPageNumber().FontSize(8).FontColor("#9ca3af");
            t.Span(" of ").FontSize(8).FontColor("#9ca3af");
            t.TotalPages().FontSize(8).FontColor("#9ca3af");
        });
    }
}
```

### Service interface

```csharp
namespace Soma.Infrastructure.Pdf;

public interface IReportCardPdfService
{
    Task<byte[]> RenderAsync(ReportCardData data, CancellationToken ct);
}

public class ReportCardPdfService : IReportCardPdfService
{
    public Task<byte[]> RenderAsync(ReportCardData data, CancellationToken ct)
    {
        var document = new ReportCardDocument(data);
        return Task.Run(() => document.GeneratePdf(), ct);
    }
}
```

### Data class — flatten everything

PDF documents should receive a fully-loaded, flat data class — never lazy-load inside the document. Compose the data in the service layer, hand off to the PDF service.

```csharp
public record ReportCardData(
    SchoolHeader School,
    StudentHeader Student,
    ExamHeader Exam,
    IReadOnlyList<ResultRow> Results,
    Summary Summary);

public record SchoolHeader(
    string Name, string? Motto, string? Address, string? Phone,
    string? Email, string? LogoUrl, byte[]? LogoBytes);

// ... etc
```

The service that orchestrates report card generation:

1. Loads student, exam, school, results from DB.
2. Downloads school logo bytes from storage (cached in memory cache for 1hr).
3. Constructs `ReportCardData`.
4. Calls `IReportCardPdfService.RenderAsync` → bytes.
5. Uploads bytes to storage at deterministic key.
6. Writes `ReportCard` row.

### Other PDF documents

Each follows the same pattern:

- `FeeStatementDocument` — fee statement per student per term
- `IdCardDocument` — student/staff ID cards (multi-card per A4 sheet)
- `AdmissionLetterDocument` — admission confirmation
- `ReceiptDocument` — M-Pesa payment receipt
- `ClassListDocument` — printable class roster
- `AttendanceRegisterDocument` — daily attendance sheet

### Performance notes

- QuestPDF is fast (~50ms per simple page) but blocking — always call from a Hangfire job, never inline in an HTTP request.
- Cache fonts and image assets in memory; QuestPDF re-embeds them per generation otherwise.
- For bulk generation (full class report cards, ~40 PDFs), batch in a single job that loops; don't fire 40 separate jobs.
- Use `QuestPDF.Settings.EnableCaching = true;` at startup.
---

## 11. M-Pesa Integration

Soma uses Safaricom's **Daraja API** for two flows:

1. **STK Push (Lipa Na M-Pesa Online)** — parent initiates fee payment from the dashboard, gets STK prompt on phone, enters PIN.
2. **C2B Paybill** — parent pays directly via M-Pesa menu using a paybill number; callback informs us.

Plus **B2C** for refunds (rare, but required for completeness).

### Configuration

```json
{
  "Mpesa": {
    "Environment": "sandbox",          // or "production"
    "BaseUrl": "https://sandbox.safaricom.co.ke",
    "ConsumerKey": "<from-daraja>",
    "ConsumerSecret": "<from-daraja>",
    "BusinessShortCode": "174379",     // sandbox; per-school in prod
    "PasskeySandbox": "<sandbox-passkey>",
    "CallbackBaseUrl": "https://api.soma.co.ke",
    "STKCallbackPath": "/public/mpesa/stk-callback",
    "C2BConfirmationPath": "/public/mpesa/c2b-confirmation",
    "C2BValidationPath": "/public/mpesa/c2b-validation"
  }
}
```

**Per-school overrides:** each school has its own paybill / till and callback URL. Stored on the `School` entity:

```csharp
public class School
{
    // ... base fields ...
    public string? MpesaPaybill { get; set; }
    public string? MpesaTillNumber { get; set; }
    public string? MpesaCallbackUrlOverride { get; set; }
    // Encrypted at rest:
    public string? MpesaConsumerKeyEncrypted { get; set; }
    public string? MpesaConsumerSecretEncrypted { get; set; }
    public string? MpesaPasskeyEncrypted { get; set; }
}
```

Use `IDataProtector` (built into ASP.NET Core) to encrypt these. Key ring stored in Postgres or Azure Key Vault.

### HTTP client setup

```csharp
// Soma.Infrastructure/Mpesa/MpesaClient.cs
builder.Services.AddHttpClient<IMpesaClient, MpesaClient>((sp, client) =>
{
    var opts = sp.GetRequiredService<IOptions<MpesaOptions>>().Value;
    client.BaseAddress = new Uri(opts.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
})
.AddPolicyHandler(GetRetryPolicy())       // Polly: 3 retries with exponential backoff
.AddPolicyHandler(GetCircuitBreakerPolicy());
```

### Access token management

Daraja access tokens last 1 hour. Cache them in Redis (or in-memory if single-instance) keyed by school.

```csharp
public class MpesaTokenProvider : IMpesaTokenProvider
{
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;

    public async Task<string> GetTokenAsync(Guid schoolId, CancellationToken ct)
    {
        return (await _cache.GetOrCreateAsync($"mpesa:token:{schoolId}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(50); // < 1hr Daraja TTL
            return await FetchTokenAsync(schoolId, ct);
        }))!;
    }

    private async Task<string> FetchTokenAsync(Guid schoolId, CancellationToken ct)
    {
        var creds = await _credsProvider.GetForSchoolAsync(schoolId, ct);
        var auth = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{creds.ConsumerKey}:{creds.ConsumerSecret}"));

        using var req = new HttpRequestMessage(HttpMethod.Get, "/oauth/v1/generate?grant_type=client_credentials");
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", auth);

        var res = await _http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();

        var body = await res.Content.ReadFromJsonAsync<MpesaTokenResponse>(ct);
        return body!.AccessToken;
    }
}
```

### STK Push flow

**Initiation:**

```
POST /fees/mpesa/stk-push
Auth: SchoolScheme JWT, Permission: fees.mpesa.initiate
Body: { feeAssignmentId, phoneNumber, amount }

→ Service validates fee assignment, amount, phone
→ Service calls MpesaClient.StkPushAsync(...)
→ Daraja returns CheckoutRequestID + MerchantRequestID
→ Service writes mpesa_transactions row:
    Status = Pending
    CheckoutRequestId, MerchantRequestId
    SchoolId, FeeAssignmentId, Amount, PhoneNumber
→ Returns { transactionId, checkoutRequestId } to frontend
→ Frontend polls GET /fees/mpesa/transactions/{id} every 3s for up to 90s
```

**STK push request:**

```csharp
public async Task<StkPushResponse> StkPushAsync(StkPushRequest req, CancellationToken ct)
{
    var token = await _tokenProvider.GetTokenAsync(req.SchoolId, ct);
    var creds = await _credsProvider.GetForSchoolAsync(req.SchoolId, ct);

    var timestamp = DateTime.UtcNow.AddHours(3).ToString("yyyyMMddHHmmss"); // EAT
    var password = Convert.ToBase64String(
        Encoding.UTF8.GetBytes($"{creds.BusinessShortCode}{creds.Passkey}{timestamp}"));

    var body = new
    {
        BusinessShortCode = creds.BusinessShortCode,
        Password = password,
        Timestamp = timestamp,
        TransactionType = "CustomerPayBillOnline",
        Amount = (int)Math.Ceiling(req.Amount),      // Daraja requires integer KES
        PartyA = NormalizePhone(req.PhoneNumber),    // 254XXXXXXXXX
        PartyB = creds.BusinessShortCode,
        PhoneNumber = NormalizePhone(req.PhoneNumber),
        CallBackURL = $"{_opts.CallbackBaseUrl}{_opts.STKCallbackPath}",
        AccountReference = req.AccountReference,     // e.g. admission number
        TransactionDesc = req.Description.Truncate(13) // Daraja 13-char limit
    };

    using var http = new HttpRequestMessage(HttpMethod.Post, "/mpesa/stkpush/v1/processrequest")
    {
        Content = JsonContent.Create(body)
    };
    http.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

    var res = await _http.SendAsync(http, ct);
    var json = await res.Content.ReadFromJsonAsync<StkPushResponse>(ct);

    if (json?.ResponseCode != "0")
        throw new MpesaException($"STK Push failed: {json?.ResponseDescription}");

    return json;
}
```

### STK callback — `[AllowAnonymous]`, idempotent, always returns success

This is the most important callback rule in the entire system:

> **POST `/public/mpesa/stk-callback` ALWAYS returns `{ ResultCode: 0, ResultDesc: "Accepted" }` — even on failure.**
> If you return an error, Safaricom retries aggressively and may eventually stop sending callbacks for your shortcode.

```csharp
[ApiController]
[Route("public/mpesa")]
[AllowAnonymous]
public class MpesaCallbackController : ControllerBase
{
    private readonly IMpesaCallbackService _service;
    private readonly ILogger<MpesaCallbackController> _logger;

    [HttpPost("stk-callback")]
    public async Task<IActionResult> StkCallback([FromBody] JsonElement body, CancellationToken ct)
    {
        try
        {
            await _service.HandleStkCallbackAsync(body, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "STK callback handler failed; raw body: {Body}", body.GetRawText());
            // Persist raw payload to mpesa_callback_log for manual review
        }

        return Ok(new { ResultCode = 0, ResultDesc = "Accepted" });
    }
}
```

### Callback handler — idempotent

```csharp
public async Task HandleStkCallbackAsync(JsonElement body, CancellationToken ct)
{
    var callback = body.GetProperty("Body").GetProperty("stkCallback");
    var checkoutRequestId = callback.GetProperty("CheckoutRequestID").GetString()!;
    var merchantRequestId = callback.GetProperty("MerchantRequestID").GetString()!;
    var resultCode = callback.GetProperty("ResultCode").GetInt32();
    var resultDesc = callback.GetProperty("ResultDesc").GetString();

    // 1. Always log the raw callback first (separate transaction)
    await _platformDb.MpesaCallbackLogs.AddAsync(new MpesaCallbackLog
    {
        Id = UuidV7.New(),
        CheckoutRequestId = checkoutRequestId,
        RawPayload = body.GetRawText(),
        ReceivedAt = DateTimeOffset.UtcNow,
    }, ct);
    await _platformDb.SaveChangesAsync(ct);

    // 2. Look up transaction by CheckoutRequestID (unique constraint on this column)
    var tx = await _platformDb.MpesaTransactions
        .FirstOrDefaultAsync(t => t.CheckoutRequestId == checkoutRequestId, ct);

    if (tx is null)
    {
        // Unmatched — write to mpesa_unmatched_payments for manual reconciliation
        await PersistUnmatchedAsync(checkoutRequestId, body, ct);
        return;
    }

    // 3. Idempotency: if already in terminal state, skip
    if (tx.Status is MpesaTransactionStatus.Completed or MpesaTransactionStatus.Failed)
    {
        _logger.LogInformation("Callback for already-processed tx {CheckoutRequestId}", checkoutRequestId);
        return;
    }

    // 4. Process based on result code
    if (resultCode == 0)
    {
        var meta = callback.GetProperty("CallbackMetadata").GetProperty("Item");
        var amount = GetMetaDecimal(meta, "Amount");
        var mpesaReceipt = GetMetaString(meta, "MpesaReceiptNumber");
        var phoneNumber = GetMetaString(meta, "PhoneNumber");

        tx.Status = MpesaTransactionStatus.Completed;
        tx.MpesaReceiptNumber = mpesaReceipt;
        tx.CompletedAt = DateTimeOffset.UtcNow;
        tx.ResultDescription = resultDesc;

        await _platformDb.SaveChangesAsync(ct);

        // Enqueue downstream work — credit the fee account
        _jobs.Enqueue<ApplyPaymentToFeeJob>(j =>
            j.ExecuteAsync(tx.SchoolId, tx.Id, CancellationToken.None));
    }
    else
    {
        tx.Status = MpesaTransactionStatus.Failed;
        tx.ResultCode = resultCode;
        tx.ResultDescription = resultDesc;
        tx.CompletedAt = DateTimeOffset.UtcNow;

        await _platformDb.SaveChangesAsync(ct);
    }
}
```

### `mpesa_transactions` table — critical constraints

```sql
CREATE TABLE mpesa_transactions (
    id                      UUID PRIMARY KEY,
    school_id               UUID NOT NULL REFERENCES schools(id),
    fee_assignment_id       UUID NULL REFERENCES fee_assignments(id),
    checkout_request_id     VARCHAR(50) NOT NULL UNIQUE,    -- IDEMPOTENCY KEY
    merchant_request_id     VARCHAR(50) NOT NULL,
    mpesa_receipt_number    VARCHAR(50) NULL UNIQUE,        -- once received, unique
    phone_number            VARCHAR(15) NOT NULL,
    amount                  DECIMAL(12,2) NOT NULL,
    status                  VARCHAR(20) NOT NULL,
    result_code             INT NULL,
    result_description      TEXT NULL,
    initiated_at            TIMESTAMPTZ NOT NULL,
    completed_at            TIMESTAMPTZ NULL,
    created_at              TIMESTAMPTZ NOT NULL,
    updated_at              TIMESTAMPTZ NULL,
    row_version             XID NOT NULL
);

CREATE INDEX idx_mpesa_tx_school_status ON mpesa_transactions(school_id, status);
CREATE INDEX idx_mpesa_tx_initiated ON mpesa_transactions(initiated_at DESC);
```

The **`checkout_request_id` UNIQUE constraint is non-negotiable**. It is the idempotency key. Without it, retried callbacks double-credit accounts.

### Polly retry policy for outbound calls

```csharp
private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy() =>
    HttpPolicyExtensions
        .HandleTransientHttpError()
        .OrResult(msg => msg.StatusCode == HttpStatusCode.TooManyRequests)
        .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)));

private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy() =>
    HttpPolicyExtensions
        .HandleTransientHttpError()
        .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));
```

### Reconciliation job

A daily Hangfire job (`ReconcileMpesaPaymentsJob`) does:

1. Find `MpesaTransactions` in `Pending` state older than 10 minutes → query Daraja `/mpesa/stkpushquery/v1/query` for actual status → update.
2. Find rows in `mpesa_unmatched_payments` → attempt to match against fee assignments by phone + amount + timing → if matched, apply.
3. Find `Failed` transactions where the user retried successfully → mark `Cancelled` and note.

### Phone number normalisation

Kenya format: `+254XXXXXXXXX`. Daraja wants `254XXXXXXXXX` (no plus). Common input variants: `07XXXXXXXX`, `+254XXXXXXXXX`, `254XXXXXXXXX`, `7XXXXXXXX`.

```csharp
public static string NormalizePhone(string input)
{
    var digits = new string(input.Where(char.IsDigit).ToArray());
    return digits switch
    {
        { Length: 9 } => "254" + digits,                              // 7XXXXXXXX
        { Length: 10 } when digits.StartsWith("0") => "254" + digits[1..],   // 07XXXXXXXX
        { Length: 12 } when digits.StartsWith("254") => digits,
        { Length: 13 } when digits.StartsWith("2540") => "254" + digits[4..],
        _ => throw new ValidationException("Invalid Kenyan phone number")
    };
}
```

Put this in `Soma.Common.Utils.KenyanPhone`.

---

## 12. SMS Integration (Africa's Talking)

### Configuration

```json
{
  "AfricasTalking": {
    "Username": "soma",
    "ApiKey": "<from-at-dashboard>",
    "Environment": "production",      // or "sandbox"
    "SenderId": "SOMA",               // alphanumeric sender ID — must be approved
    "BaseUrl": "https://api.africastalking.com"
  }
}
```

### Client

```csharp
public interface ISmsClient
{
    Task<SmsResult> SendAsync(string to, string message, CancellationToken ct);
    Task<IReadOnlyList<SmsResult>> SendBulkAsync(IReadOnlyList<string> recipients, string message, CancellationToken ct);
}

public class AfricasTalkingSmsClient : ISmsClient
{
    private readonly HttpClient _http;
    private readonly AfricasTalkingOptions _opts;

    public async Task<SmsResult> SendAsync(string to, string message, CancellationToken ct)
    {
        var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("username", _opts.Username),
            new KeyValuePair<string, string>("to", KenyanPhone.NormalizeWithPlus(to)),
            new KeyValuePair<string, string>("message", message),
            new KeyValuePair<string, string>("from", _opts.SenderId)
        });

        using var req = new HttpRequestMessage(HttpMethod.Post, "/version1/messaging")
        { Content = content };
        req.Headers.Add("apiKey", _opts.ApiKey);
        req.Headers.Add("Accept", "application/json");

        var res = await _http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();

        var body = await res.Content.ReadFromJsonAsync<AfricasTalkingResponse>(ct);
        var recipient = body!.SmsMessageData.Recipients.FirstOrDefault();

        return new SmsResult(
            Success: recipient?.StatusCode == 101 || recipient?.StatusCode == 102,
            ProviderMessageId: recipient?.MessageId,
            Cost: recipient?.Cost,
            StatusDescription: recipient?.Status);
    }
}
```

### Bulk SMS — always via Hangfire

Synchronous bulk SMS is forbidden. Always enqueue:

```csharp
public async Task<Guid> SendBulkSmsAsync(BulkSmsRequest req, CancellationToken ct)
{
    // Check tier — feature:bulk_sms required
    // Check SMS credit balance for the school
    // Create sms_campaign row
    // Enqueue Hangfire job that processes recipients in batches of 100

    var campaign = new SmsCampaign
    {
        Id = UuidV7.New(),
        SchoolId = _school.Id,
        Message = req.Message,
        TotalRecipients = req.Recipients.Count,
        Status = SmsCampaignStatus.Queued,
        InitiatedBy = _user.Id,
    };
    _db.SmsCampaigns.Add(campaign);
    await _db.SaveChangesAsync(ct);

    _jobs.Enqueue<SendSmsCampaignJob>(j =>
        j.ExecuteAsync(_school.Id, campaign.Id, CancellationToken.None));

    return campaign.Id;
}
```

### SMS credit accounting

Each school pre-pays SMS credit. Stored on `SchoolSmsBalance` table. Every send debits the balance with the actual cost returned by AT. If balance drops below threshold, send alert email + dashboard notification.

```csharp
public async Task<bool> ReserveCreditAsync(Guid schoolId, decimal estimatedCost, CancellationToken ct)
{
    // Optimistic concurrency: use row version
    var balance = await _db.SchoolSmsBalances
        .FirstOrDefaultAsync(b => b.SchoolId == schoolId, ct);

    if (balance is null || balance.AvailableCredit < estimatedCost)
        return false;

    balance.AvailableCredit -= estimatedCost;
    await _db.SaveChangesAsync(ct);   // throws on concurrency conflict
    return true;
}
```

### Delivery report callback

Africa's Talking can POST delivery reports to our endpoint. Configure in the AT dashboard:

```
POST /public/sms/delivery-report  → updates SmsMessage row status
POST /public/sms/inbound          → handles inbound SMS (for OTP replies, etc.)
```

Same `[AllowAnonymous]` + always return 200 pattern as M-Pesa.

### Templates — never inline strings

All SMS message bodies live in `SmsTemplates.cs` constants, with `{placeholder}` interpolation:

```csharp
public static class SmsTemplates
{
    public const string FeeReceiptConfirmation =
        "Dear {GuardianName}, payment of KES {Amount} received for {StudentName} ({AdmissionNo}). " +
        "Balance: KES {Balance}. Receipt: {Receipt}. - {SchoolName}";

    public const string FeeReminderDue =
        "Dear {GuardianName}, {StudentName}'s fee balance of KES {Balance} is due on {DueDate}. " +
        "Pay via Paybill {Paybill}, Account {AdmissionNo}. - {SchoolName}";

    public const string ExamResultsReady =
        "Dear {GuardianName}, {StudentName}'s {ExamName} results are now available. " +
        "Login at {SchoolDomain} to view. - {SchoolName}";
}
```

A `SmsTemplateRenderer` does the substitution and validates that all `{placeholders}` are filled.

### SMS length and cost

Standard SMS = 160 chars (GSM-7). Each segment costs ~KES 0.80 via AT. Reject (or warn) on messages > 3 segments. Surface estimated cost in the UI before sending.

---

## 13. Email Integration (Resend)

### Why Resend

Simpler API than SendGrid/Mailgun. Generous free tier (3,000/mo). Good deliverability. React/MJML template support if needed later.

### Configuration

```json
{
  "Resend": {
    "ApiKey": "<from-resend>",
    "FromAddress": "noreply@soma.co.ke",
    "FromName": "Soma",
    "ReplyTo": "support@soma.co.ke"
  }
}
```

### Client

```csharp
public interface IEmailClient
{
    Task SendAsync(EmailMessage message, CancellationToken ct);
}

public record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string? TextBody = null,
    IReadOnlyList<EmailAttachment>? Attachments = null,
    string? ReplyTo = null);

public class ResendEmailClient : IEmailClient
{
    public async Task SendAsync(EmailMessage msg, CancellationToken ct)
    {
        var payload = new
        {
            from = $"{_opts.FromName} <{_opts.FromAddress}>",
            to = new[] { msg.To },
            subject = msg.Subject,
            html = msg.HtmlBody,
            text = msg.TextBody,
            reply_to = msg.ReplyTo ?? _opts.ReplyTo,
            attachments = msg.Attachments?.Select(a => new
            {
                filename = a.FileName,
                content = Convert.ToBase64String(a.Content)
            })
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails")
        {
            Content = JsonContent.Create(payload, options: new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull })
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _opts.ApiKey);

        var res = await _http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
    }
}
```

### Templates

HTML templates live in `Soma.Infrastructure/Email/Templates/` as `.html` files with `{placeholders}`. Loaded as embedded resources. A `EmailTemplateRenderer` does substitution + a plain-text fallback (auto-generated by stripping HTML).

```
Templates/
├── WelcomeSchoolOwner.html
├── InviteStaff.html
├── PasswordReset.html
├── FeeReceipt.html
├── SubscriptionRenewalDue.html
├── SubscriptionExpired.html
└── ImpersonationAccessNotice.html
```

Use partials (header + footer) via simple `{{IncludePartial:Header}}` token if needed; don't introduce a templating engine (Razor or Scriban) until you have 20+ templates.

### Always via Hangfire for non-critical

Transactional emails that block a user action (password reset, OTP) — send inline.
Anything else (receipts, reminders, summaries) — enqueue to the `email` queue.

```csharp
_jobs.Enqueue<SendEmailJob>(j =>
    j.ExecuteAsync(new EmailMessage(...), CancellationToken.None));
```
---

## 14. File Storage

### Abstraction

```csharp
namespace Soma.Common.Abstractions;

public interface IStorageService
{
    Task<string> UploadAsync(string key, Stream content, string contentType, CancellationToken ct);
    Task DeleteAsync(string key, CancellationToken ct);
    Task DeleteByUrlAsync(string url, CancellationToken ct);
    Task<Stream> DownloadAsync(string key, CancellationToken ct);
    Task<string> GetSignedUrlAsync(string key, TimeSpan validity, CancellationToken ct);
    bool TryParseKey(string url, out string key);
}
```

### Key naming convention (canonical)

```
schools/{schoolId}/logo.{ext}
schools/{schoolId}/branding/{filename}
students/{schoolId}/{studentId}.{ext}                  # photo
report-cards/{schoolId}/{examId}/{studentId}.pdf
fee-statements/{schoolId}/{academicYear}/{studentId}.pdf
id-cards/{schoolId}/{batchId}/{studentId}.pdf
uploads/{schoolId}/temp/{guid}.{ext}                   # 24h TTL
```

**Always include `schoolId` as the second path segment.** This makes per-school cleanup trivial (`DELETE WHERE prefix = 'students/{schoolId}/'`).

### Implementations

**`R2StorageService` (production):**

```csharp
public class R2StorageService : IStorageService
{
    private readonly IAmazonS3 _s3;
    private readonly R2Options _opts;

    public async Task<string> UploadAsync(string key, Stream content, string contentType, CancellationToken ct)
    {
        var req = new PutObjectRequest
        {
            BucketName = _opts.Bucket,
            Key = key,
            InputStream = content,
            ContentType = contentType,
            // Disable ACL — R2 uses bucket-level access only
        };

        await _s3.PutObjectAsync(req, ct);
        return $"{_opts.PublicBaseUrl}/{key}";
    }
    // ... rest of implementation
}
```

Configure `IAmazonS3` for R2:

```csharp
builder.Services.AddSingleton<IAmazonS3>(sp =>
{
    var opts = sp.GetRequiredService<IOptions<R2Options>>().Value;
    var creds = new BasicAWSCredentials(opts.AccessKeyId, opts.SecretAccessKey);
    return new AmazonS3Client(creds, new AmazonS3Config
    {
        ServiceURL = opts.EndpointUrl,    // https://{account-id}.r2.cloudflarestorage.com
        ForcePathStyle = true,
        SignatureVersion = "4"
    });
});
```

**`LocalDiskStorageService` (dev only):**

```csharp
public class LocalDiskStorageService : IStorageService
{
    private readonly string _root;
    private readonly string _publicBase;   // e.g. "http://localhost:5000/uploads"

    public async Task<string> UploadAsync(string key, Stream content, string contentType, CancellationToken ct)
    {
        var path = Path.Combine(_root, key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var fs = File.Create(path);
        await content.CopyToAsync(fs, ct);
        return $"{_publicBase}/{key}";
    }
}
```

Served by ASP.NET Core static files in dev:

```csharp
if (app.Environment.IsDevelopment())
{
    var uploadDir = Path.Combine(builder.Environment.ContentRootPath, "uploads");
    Directory.CreateDirectory(uploadDir);

    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(uploadDir),
        RequestPath = "/uploads"
    });
}
```

### Registration

```csharp
if (builder.Environment.IsDevelopment())
    builder.Services.AddSingleton<IStorageService, LocalDiskStorageService>();
else
    builder.Services.AddSingleton<IStorageService, R2StorageService>();
```

### Upload validation

Every upload goes through validation:

| Asset type | Max size | Allowed MIME | Allowed ext |
|---|---|---|---|
| Student photo | 5 MB | `image/jpeg`, `image/png`, `image/webp` | `.jpg`, `.jpeg`, `.png`, `.webp` |
| School logo | 2 MB | `image/jpeg`, `image/png`, `image/svg+xml` | `.jpg`, `.jpeg`, `.png`, `.svg` |
| Document import (CSV) | 10 MB | `text/csv` | `.csv` |
| Receipt attachment | 2 MB | `application/pdf`, `image/*` | `.pdf`, `.jpg`, `.png` |
| Generated PDF (write-only by system) | 20 MB | `application/pdf` | `.pdf` |

Validate both MIME and extension (don't trust one). For images, sniff the magic bytes too — `<svg>` can contain JavaScript.

### Delete-before-replace

When replacing a file (e.g. student photo update):

```csharp
if (!string.IsNullOrEmpty(student.PhotoUrl))
    await _storage.DeleteByUrlAsync(student.PhotoUrl, ct);

var newUrl = await _storage.UploadAsync(key, stream, contentType, ct);
student.PhotoUrl = newUrl;
```

Never leak orphan files.

### Signed URLs for sensitive content

Report cards and fee statements should not be publicly accessible. Use signed URLs with short TTL:

```csharp
public Task<string> GetSignedUrlAsync(string key, TimeSpan validity, CancellationToken ct)
{
    var req = new GetPreSignedUrlRequest
    {
        BucketName = _opts.Bucket,
        Key = key,
        Expires = DateTime.UtcNow.Add(validity),
        Verb = HttpVerb.GET
    };
    return Task.FromResult(_s3.GetPreSignedURL(req));
}
```

Default TTL: 15 minutes. The frontend requests the signed URL on demand; the URL itself is never stored.

---

## 15. Auditing

Two layers, separate concerns.

### Layer 1 — Automatic baseline (interceptor)

`AuditLogInterceptor` runs on every `SaveChangesAsync` and writes an `audit_logs` row for every Add/Update/Delete on auditable entities. **Captures the fact** that something changed, with field-level diff.

```csharp
public class AuditLogInterceptor : SaveChangesInterceptor
{
    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken ct = default)
    {
        var context = eventData.Context;
        if (context is null) return result;

        var entries = context.ChangeTracker.Entries()
            .Where(e => e.Entity is IAuditable &&
                        (e.State == EntityState.Added ||
                         e.State == EntityState.Modified ||
                         e.State == EntityState.Deleted))
            .ToList();

        foreach (var entry in entries)
        {
            var log = BuildAuditLog(entry);
            // Queue for separate insert — don't extend the current transaction
            _auditQueue.Enqueue(log);
        }

        return result;
    }
}
```

`audit_logs` schema:

```sql
CREATE TABLE audit_logs (
    id              UUID PRIMARY KEY,
    school_id       UUID NULL,        -- null for platform actions
    actor_user_id   UUID NULL,
    actor_role_slug VARCHAR(50) NULL,
    actor_type      VARCHAR(20) NOT NULL, -- 'user' | 'system' | 'impersonation' | 'webhook'
    impersonated_by UUID NULL,
    entity_type     VARCHAR(100) NOT NULL,
    entity_id       UUID NOT NULL,
    action          VARCHAR(50) NOT NULL, -- 'create' | 'update' | 'delete' | 'login' | etc.
    old_values      JSONB NULL,
    new_values      JSONB NULL,
    changes         JSONB NULL,         -- diff: { field: { old, new } }
    ip_address      INET NULL,
    user_agent      TEXT NULL,
    occurred_at     TIMESTAMPTZ NOT NULL,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_audit_school_occurred ON audit_logs(school_id, occurred_at DESC);
CREATE INDEX idx_audit_entity ON audit_logs(entity_type, entity_id);
CREATE INDEX idx_audit_actor ON audit_logs(actor_user_id, occurred_at DESC);
```

### Layer 2 — Explicit business audit (service)

For business-meaningful events that aren't just CRUD (e.g. "Fee waiver applied", "Subscription downgraded", "Student transferred between classes"), services call `IAuditService.LogAsync` explicitly.

```csharp
public interface IAuditService
{
    Task LogAsync(
        string entityType,
        Guid entityId,
        AuditAction action,
        object? oldValue = null,
        object? newValue = null,
        string? note = null,
        CancellationToken ct = default);
}
```

The service serialises old/new to JSON, computes the diff, redacts sensitive fields via `Sanitise()`, and writes the row.

### Sanitisation

`Soma.Common.Utils.Sanitiser` redacts known-sensitive fields before serialisation:

```csharp
public static class Sanitiser
{
    private static readonly HashSet<string> SensitiveFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "passwordHash", "passwordSalt",
        "consumerKey", "consumerSecret", "passkey",
        "apiKey", "secret", "token", "refreshToken",
        "nationalId", "kraPin",            // KDPA-sensitive
        "creditCardNumber", "cvv"
    };

    public static JsonNode? Sanitise(object? obj)
    {
        if (obj is null) return null;
        var node = JsonSerializer.SerializeToNode(obj);
        Recurse(node);
        return node;
    }

    private static void Recurse(JsonNode? node)
    {
        // ... walks tree, replaces values of SensitiveFields keys with "[REDACTED]"
    }
}
```

### Reading audit logs

`GET /audit-log` — feature: `audit_log` (Growth tier+), permission: `audit.read`.

Filterable by:
- `entityType`, `entityId`
- `actorUserId`
- `action`
- `dateFrom`, `dateTo`
- Free text in `changes` JSONB

Always join `users` table to surface actor name:

```csharp
var q =
    from log in _db.AuditLogs.AsNoTracking()
    join user in _db.Users.AsNoTracking() on log.ActorUserId equals user.Id into u
    from user in u.DefaultIfEmpty()
    where log.SchoolId == _school.Id
    orderby log.OccurredAt descending
    select new AuditLogResponseDto(
        log.Id, log.EntityType, log.EntityId, log.Action,
        user != null ? user.FullName : "(system)",
        log.OccurredAt, log.Changes);
```

### Retention

Audit logs retained for **5 years minimum** (KDPA requirement for educational records). Old logs partitioned by month and archived to S3 Glacier (or R2 Archive class) after 1 year.

---

## 16. Cross-Cutting Patterns

### Exception handling

Domain exceptions in `Soma.Common.Exceptions`:

```csharp
public abstract class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
    public virtual int StatusCode => 400;
}

public class NotFoundException(string resource) : DomainException("not_found", $"{resource} not found")
{
    public override int StatusCode => 404;
}

public class ConflictException(string code) : DomainException(code, code)
{
    public override int StatusCode => 409;
}

public class ValidationException(string message) : DomainException("validation_failed", message)
{
    public override int StatusCode => 400;
}

public class ForbiddenException(string code = "forbidden") : DomainException(code, code)
{
    public override int StatusCode => 403;
}

public class MpesaException(string message) : DomainException("mpesa_error", message)
{
    public override int StatusCode => 502;
}
```

Global exception middleware translates to RFC 7807 ProblemDetails:

```csharp
public class ExceptionHandlingMiddleware
{
    public async Task Invoke(HttpContext context)
    {
        try { await _next(context); }
        catch (DomainException ex)
        {
            await WriteProblem(context, ex.StatusCode, ex.Code, ex.Message);
        }
        catch (FluentValidation.ValidationException ex)
        {
            await WriteValidationProblem(context, ex);
        }
        catch (DbUpdateConcurrencyException)
        {
            await WriteProblem(context, 409, "concurrency_conflict",
                "The record was modified by another user. Please refresh.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            await WriteProblem(context, 500, "internal_error",
                app.Environment.IsDevelopment() ? ex.Message : "An unexpected error occurred");
        }
    }
}
```

Response shape:

```json
{
  "type": "https://soma.co.ke/errors/not_found",
  "title": "not_found",
  "status": 404,
  "detail": "student not found",
  "traceId": "00-abc...-xyz-01",
  "errors": {
    "fieldName": ["error message"]
  }
}
```

### Logging — Serilog with structured fields

```csharp
builder.Host.UseSerilog((ctx, services, config) => config
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "Soma.Api")
    .Enrich.WithProperty("Environment", ctx.HostingEnvironment.EnvironmentName)
    .WriteTo.Console(new RenderedCompactJsonFormatter())
    .WriteTo.Seq(ctx.Configuration["Serilog:SeqUrl"]!));
```

A custom middleware enriches every log entry with `school_id`, `user_id`, `correlation_id`:

```csharp
public class LogEnrichmentMiddleware
{
    public async Task Invoke(HttpContext context, IDiagnosticContext diag)
    {
        diag.Set("CorrelationId", context.TraceIdentifier);

        if (context.Items["CurrentSchool"] is ResolvedSchool school)
            diag.Set("SchoolId", school.Id);

        if (context.User.Identity?.IsAuthenticated == true)
        {
            diag.Set("UserId", context.User.FindFirstValue("sub"));
            diag.Set("RoleSlug", context.User.FindFirstValue("role_slug"));
        }

        await _next(context);
    }
}
```

**Never log:** password, JWT contents, M-Pesa credentials, national IDs. Use `Sanitiser` if logging any DTO that might contain them.

### Rate limiting

```csharp
builder.Services.AddRateLimiter(opts =>
{
    opts.RejectionStatusCode = 429;

    // Global per-IP fallback
    opts.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
    {
        var ip = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 100,
            Window = TimeSpan.FromMinutes(1)
        });
    });

    // Named policies
    opts.AddPolicy("auth", http =>
    {
        var ip = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1)
        });
    });

    opts.AddPolicy("mpesa-initiate", http =>
    {
        var school = http.Items["CurrentSchool"] as ResolvedSchool;
        var key = $"mpesa:{school?.Id}";
        return RateLimitPartition.GetTokenBucketLimiter(key, _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = 10,
            ReplenishmentPeriod = TimeSpan.FromSeconds(6),
            TokensPerPeriod = 1
        });
    });
});

// On endpoints:
[EnableRateLimiting("auth")]
public async Task<...> Login(...)
```

### Health checks

```csharp
builder.Services.AddHealthChecks()
    .AddNpgSql(config.GetConnectionString("Soma")!, name: "postgres")
    .AddRedis(config.GetConnectionString("Redis")!, name: "redis")
    .AddCheck<MpesaHealthCheck>("mpesa-daraja")
    .AddHangfire(_ => { });

app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new()
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
```

### Clock abstraction

```csharp
public interface IClock
{
    DateTimeOffset UtcNow { get; }
    DateTimeOffset EatNow { get; }
    DateOnly TodayEat { get; }
}

public class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    public DateTimeOffset EatNow => UtcNow.ToOffset(TimeSpan.FromHours(3));
    public DateOnly TodayEat => DateOnly.FromDateTime(EatNow.DateTime);
}
```

Inject `IClock` into services; never use `DateTime.Now` or `DateTimeOffset.UtcNow` directly. Makes services testable.

### Current user / current school accessors

```csharp
public interface ICurrentUser
{
    Guid Id { get; }
    Guid? RoleId { get; }
    string? RoleSlug { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
    bool IsImpersonating { get; }
    Guid? ImpersonatedBy { get; }
}

public class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _http;
    public Guid Id => Guid.Parse(_http.HttpContext!.User.FindFirstValue("sub")!);
    public bool IsAuthenticated => _http.HttpContext?.User.Identity?.IsAuthenticated == true;
    // ... etc
}
```

Registered as scoped.

### Concurrency

Optimistic concurrency on every mutable entity via `xmin` (`b.Property(x => x.RowVersion).IsRowVersion()`). On `DbUpdateConcurrencyException`, return 409 with `concurrency_conflict` code; frontend should refresh and retry.

### Time zone

**All datetimes in the database are UTC.** All datetimes returned to API clients are ISO 8601 with offset. Frontend handles display conversion to EAT.

`DateOnly` fields (date of birth, exam date, fee due date) have no time zone — they're calendar dates.

Hangfire timezone is explicitly set to `Africa/Nairobi` for recurring jobs (so "daily at 5 AM" means 5 AM Nairobi time).

---
---

## 17. Local Development with Docker

Soma runs end-to-end on a single `docker compose up`. No manual Postgres install, no Redis setup, no fiddling with `psql` to create roles. A new contributor should be productive in under 10 minutes.

### Repository layout

```
.
├── src/                              # .NET source
├── tests/
├── docker/
│   ├── api.Dockerfile                # Soma.Api PROD image
│   ├── api.dev.Dockerfile            # Soma.Api DEV image (watch, debugger, tooling)
│   ├── postgres/
│   │   ├── 01-create-roles.sql       # Creates soma_app, soma_platform, soma_admin
│   │   ├── 02-create-extensions.sql  # uuid-ossp, pg_trgm, citext
│   │   └── 03-create-databases.sql   # soma, soma_hangfire
│   └── seed/
│       └── README.md                 # How to run seed data
├── docker-compose.yml                # Base: infra + prod-shape API
├── docker-compose.dev.yml            # Dev overlay: swaps API to dev image + watch (COMMITTED)
├── docker-compose.override.yml       # Personal overrides (gitignored, optional)
├── docker-compose.prod.yml           # Production-ish profile (for CI / smoke tests)
├── .env.example                      # Committed template
├── .env                              # Local secrets (gitignored)
├── .dockerignore
└── Makefile                          # Dev command shortcuts
```

**Rule:** All Docker assets live under `docker/`. The root has only the compose files and ignore files. Don't litter the repo root.

### Production Dockerfile — multi-stage, non-root, healthcheck

This is the image that ships. For active development, see the dev Dockerfile further down.

```dockerfile
# docker/api.Dockerfile

# ---------- Stage 1: restore + build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0-jammy AS build
WORKDIR /src

# Copy csproj files first for layer caching
COPY ["Soma.sln", "./"]
COPY ["src/Soma.Api/Soma.Api.csproj", "src/Soma.Api/"]
COPY ["src/Soma.Common/Soma.Common.csproj", "src/Soma.Common/"]
COPY ["src/Soma.Infrastructure/Soma.Infrastructure.csproj", "src/Soma.Infrastructure/"]
COPY ["src/Soma.Modules.Identity/Soma.Modules.Identity.csproj", "src/Soma.Modules.Identity/"]
COPY ["src/Soma.Modules.Students/Soma.Modules.Students.csproj", "src/Soma.Modules.Students/"]
COPY ["src/Soma.Modules.Fees/Soma.Modules.Fees.csproj", "src/Soma.Modules.Fees/"]
COPY ["src/Soma.Modules.Academics/Soma.Modules.Academics.csproj", "src/Soma.Modules.Academics/"]
COPY ["src/Soma.Modules.Attendance/Soma.Modules.Attendance.csproj", "src/Soma.Modules.Attendance/"]
COPY ["src/Soma.Modules.Timetable/Soma.Modules.Timetable.csproj", "src/Soma.Modules.Timetable/"]
COPY ["src/Soma.Modules.ReportCards/Soma.Modules.ReportCards.csproj", "src/Soma.Modules.ReportCards/"]
COPY ["src/Soma.Modules.Communications/Soma.Modules.Communications.csproj", "src/Soma.Modules.Communications/"]
COPY ["src/Soma.Modules.Audit/Soma.Modules.Audit.csproj", "src/Soma.Modules.Audit/"]
COPY ["src/Soma.Modules.Billing/Soma.Modules.Billing.csproj", "src/Soma.Modules.Billing/"]
COPY ["src/Soma.Modules.Platform/Soma.Modules.Platform.csproj", "src/Soma.Modules.Platform/"]

RUN dotnet restore "Soma.sln"

# Copy the rest of the source and build
COPY src/ ./src/
RUN dotnet publish "src/Soma.Api/Soma.Api.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ---------- Stage 2: runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0-jammy AS runtime
WORKDIR /app

# Non-root user (UID 1000 matches host dev user typically)
RUN groupadd -g 1000 soma && \
    useradd -u 1000 -g soma -m -s /bin/bash soma && \
    mkdir -p /app/uploads /app/data-protection-keys && \
    chown -R soma:soma /app

# Install curl for healthcheck only — avoid bloat
RUN apt-get update && \
    apt-get install -y --no-install-recommends curl ca-certificates && \
    rm -rf /var/lib/apt/lists/*

# QuestPDF fonts — Inter must be present for report cards
COPY --chown=soma:soma docker/fonts/ /usr/share/fonts/truetype/soma/
RUN fc-cache -f

COPY --chown=soma:soma --from=build /app/publish .

USER soma

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_USE_POLLING_FILE_WATCHER=true

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD curl -f http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "Soma.Api.dll"]
```

**Rules:**

- **Multi-stage** — final image only contains the runtime + published binaries. ~250 MB instead of ~1.5 GB.
- **Non-root user** (`soma`, UID 1000). The container never runs as root. If a CVE escapes the sandbox, it has nothing.
- **Healthcheck** uses `/health/live` (defined in §16). Compose and orchestrators use this to mark the container ready.
- **Fonts baked in.** QuestPDF needs Inter installed system-wide for report card rendering. Put `Inter-*.ttf` files under `docker/fonts/` in the repo. Don't rely on Microsoft Sans Serif or Liberation fallbacks — Kenyan school names with Swahili characters render oddly.
- **No build tools in runtime.** Anything from the SDK image stays in stage 1.

### .dockerignore

Critical for fast builds. Don't ship `bin/`, `obj/`, IDE files, or git history to the build context.

```
**/bin/
**/obj/
**/.vs/
**/.vscode/
**/.idea/
**/*.user
**/*.suo
.git/
.gitignore
.github/
**/node_modules/
**/dist/
**/coverage/
**/.env
**/.env.*
!**/.env.example
docker-compose.override.yml
README.md
docs/
**/TestResults/
**/uploads/
```

### docker-compose.yml — development stack

```yaml
# docker-compose.yml
name: soma

services:
  postgres:
    image: postgres:15-alpine
    container_name: soma-postgres
    restart: unless-stopped
    environment:
      POSTGRES_USER: soma_admin
      POSTGRES_PASSWORD: ${POSTGRES_ADMIN_PASSWORD}
      POSTGRES_DB: postgres
      POSTGRES_INITDB_ARGS: "--encoding=UTF8 --locale=C.UTF-8"
      # Passed through to init scripts via env substitution
      SOMA_APP_PASSWORD: ${POSTGRES_APP_PASSWORD}
      SOMA_PLATFORM_PASSWORD: ${POSTGRES_PLATFORM_PASSWORD}
    ports:
      - "127.0.0.1:5432:5432"   # bind to loopback only — never expose externally
    volumes:
      - postgres-data:/var/lib/postgresql/data
      - ./docker/postgres:/docker-entrypoint-initdb.d:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U soma_admin -d postgres"]
      interval: 5s
      timeout: 5s
      retries: 10
      start_period: 10s
    networks:
      - soma-net

  redis:
    image: redis:7-alpine
    container_name: soma-redis
    restart: unless-stopped
    command:
      - redis-server
      - --maxmemory
      - 256mb
      - --maxmemory-policy
      - allkeys-lru
      - --requirepass
      - ${REDIS_PASSWORD}
    ports:
      - "127.0.0.1:6379:6379"
    volumes:
      - redis-data:/data
    healthcheck:
      test: ["CMD", "redis-cli", "-a", "${REDIS_PASSWORD}", "ping"]
      interval: 5s
      timeout: 5s
      retries: 10
    networks:
      - soma-net

  api:
    build:
      context: .
      dockerfile: docker/api.Dockerfile
    container_name: soma-api
    restart: unless-stopped
    depends_on:
      postgres:
        condition: service_healthy
      redis:
        condition: service_healthy
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ASPNETCORE_URLS: http://+:8080

      ConnectionStrings__Soma: >-
        Host=postgres;Port=5432;Database=soma;
        Username=soma_app;Password=${POSTGRES_APP_PASSWORD};
        Pooling=true;Minimum Pool Size=2;Maximum Pool Size=20
      ConnectionStrings__SomaPlatform: >-
        Host=postgres;Port=5432;Database=soma;
        Username=soma_platform;Password=${POSTGRES_PLATFORM_PASSWORD}
      ConnectionStrings__SomaMigrations: >-
        Host=postgres;Port=5432;Database=soma;
        Username=soma_admin;Password=${POSTGRES_ADMIN_PASSWORD}
      ConnectionStrings__SomaHangfire: >-
        Host=postgres;Port=5432;Database=soma_hangfire;
        Username=soma_admin;Password=${POSTGRES_ADMIN_PASSWORD}
      ConnectionStrings__Redis: >-
        redis:6379,password=${REDIS_PASSWORD},abortConnect=false

      Jwt__School__Key: ${JWT_SCHOOL_KEY}
      Jwt__School__Issuer: soma-school
      Jwt__School__Audience: soma-school-dashboard
      Jwt__Platform__Key: ${JWT_PLATFORM_KEY}
      Jwt__Platform__Issuer: soma-platform
      Jwt__Platform__Audience: soma-platform-admin

      Mpesa__Environment: sandbox
      Mpesa__BaseUrl: https://sandbox.safaricom.co.ke
      Mpesa__ConsumerKey: ${MPESA_CONSUMER_KEY}
      Mpesa__ConsumerSecret: ${MPESA_CONSUMER_SECRET}
      Mpesa__BusinessShortCode: "174379"
      Mpesa__PasskeySandbox: ${MPESA_PASSKEY}
      Mpesa__CallbackBaseUrl: ${MPESA_CALLBACK_BASE_URL}

      AfricasTalking__Username: ${AT_USERNAME}
      AfricasTalking__ApiKey: ${AT_API_KEY}
      AfricasTalking__Environment: sandbox
      AfricasTalking__SenderId: ${AT_SENDER_ID}

      Resend__ApiKey: ${RESEND_API_KEY}
      Resend__FromAddress: noreply@soma.co.ke
      Resend__FromName: Soma

      Storage__Provider: Local   # Switch to "R2" for staging/prod
      Storage__Local__Root: /app/uploads
      Storage__Local__PublicBase: http://localhost:5000/uploads

      BaseDomain: lvh.me
      BaseDomainParts: "2"
      ReservedSubdomains__0: admin
      ReservedSubdomains__1: api
      ReservedSubdomains__2: www
      ReservedSubdomains__3: help
      ReservedSubdomains__4: app
      ReservedSubdomains__5: status

      Serilog__MinimumLevel__Default: Information
      Serilog__MinimumLevel__Override__Microsoft: Warning
      Serilog__MinimumLevel__Override__Microsoft.EntityFrameworkCore: Warning
    ports:
      - "127.0.0.1:5000:8080"
    volumes:
      - api-uploads:/app/uploads
      - api-keys:/app/data-protection-keys
    networks:
      - soma-net

  # Optional: log aggregation in dev
  seq:
    image: datalust/seq:latest
    container_name: soma-seq
    restart: unless-stopped
    environment:
      ACCEPT_EULA: "Y"
    ports:
      - "127.0.0.1:5341:80"
    volumes:
      - seq-data:/data
    networks:
      - soma-net
    profiles: ["with-seq"]      # only starts with: docker compose --profile with-seq up

  # Optional: pgAdmin for browsing the DB
  pgadmin:
    image: dpage/pgadmin4:latest
    container_name: soma-pgadmin
    restart: unless-stopped
    environment:
      PGADMIN_DEFAULT_EMAIL: dev@soma.co.ke
      PGADMIN_DEFAULT_PASSWORD: ${PGADMIN_PASSWORD:-dev}
      PGADMIN_CONFIG_SERVER_MODE: "False"
    ports:
      - "127.0.0.1:5050:80"
    volumes:
      - pgadmin-data:/var/lib/pgadmin
    networks:
      - soma-net
    profiles: ["with-pgadmin"]

volumes:
  postgres-data:
  redis-data:
  api-uploads:
  api-keys:
  seq-data:
  pgadmin-data:

networks:
  soma-net:
    driver: bridge
```

**Notes on the compose file:**

- **Ports bound to `127.0.0.1`** — never `0.0.0.0`. Local dev should not be reachable from the LAN. `5432:5432` exposed to the world is the most common dev-env breach vector.
- **Healthchecks on dependencies** — `api` waits for Postgres + Redis to be **healthy**, not just started. Prevents the famous "service ready before DB" race.
- **Named volumes for state** — Postgres data, uploads, data protection keys. Survives `docker compose down`. Wiped by `docker compose down -v`.
- **Profiles for optional services** — Seq (logs) and pgAdmin are opt-in. Default startup stays lean: `postgres + redis + api`. Add `--profile with-seq` when needed.
- **No `dev` mounts on the API by default** — running the prod-shape image locally catches container-only bugs early. For hot-reload, debugging, and active development, see the dev Dockerfile + `docker-compose.dev.yml` below.

### Dev Dockerfile — hot reload, debugger, dev tooling

The production Dockerfile above is correct for shipping but wrong for development: no source mounts, no `dotnet watch`, no debugger, no NuGet cache reuse. A separate dev image solves all of this.

**`docker/api.dev.Dockerfile`**

```dockerfile
# docker/api.dev.Dockerfile
# Dev image: SDK base, hot reload, vsdbg, host-UID matching.
# NEVER ship this to production.

FROM mcr.microsoft.com/dotnet/sdk:8.0-jammy

# Match host UID/GID so mounted source files don't end up root-owned on Linux.
# On macOS/Windows Docker Desktop this is harmless (filesystem translation handles it).
ARG USER_ID=1000
ARG GROUP_ID=1000

# Dev-only system packages
RUN apt-get update && \
    apt-get install -y --no-install-recommends \
        curl ca-certificates git vim less procps jq unzip && \
    rm -rf /var/lib/apt/lists/*

# QuestPDF fonts (same as prod image — keeps PDFs identical in dev)
COPY docker/fonts/ /usr/share/fonts/truetype/soma/
RUN fc-cache -f

# vsdbg — VS Code / Rider remote debugger. Pulled at build time so containers
# start fast and work offline.
RUN curl -sSL https://aka.ms/getvsdbgsh | \
    bash /dev/stdin -v latest -l /vsdbg && \
    chmod -R a+rx /vsdbg

# Create a soma user matching host UID. Tools and caches live in its home
# so the dev never deals with root-owned files on bind mounts.
RUN groupadd -g ${GROUP_ID} soma && \
    useradd -u ${USER_ID} -g soma -m -s /bin/bash soma && \
    mkdir -p /app/uploads /app/data-protection-keys \
             /home/soma/.nuget/packages /home/soma/.dotnet/tools && \
    chown -R soma:soma /app /home/soma

USER soma

# Install dotnet-ef into the user tools dir (so `make migrate` Just Works)
RUN dotnet tool install --global dotnet-ef --version 8.*

ENV PATH="/home/soma/.dotnet/tools:${PATH}" \
    NUGET_PACKAGES=/home/soma/.nuget/packages \
    ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Development \
    DOTNET_USE_POLLING_FILE_WATCHER=true \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_NOLOGO=true \
    DOTNET_CLI_TELEMETRY_OPTOUT=true

WORKDIR /src

EXPOSE 8080

# No ENTRYPOINT — docker-compose.dev.yml supplies the `dotnet watch` command.
# This keeps the image reusable for ad-hoc commands (`make test`, `make migrate`).
```

**What makes this a *dev* image, specifically:**

| Concern | Choice | Why |
|---|---|---|
| Base image | `sdk:8.0-jammy` (~700 MB) | Need `dotnet watch`, `dotnet ef`, MSBuild. Size doesn't matter locally. |
| User | Non-root, configurable UID | Source files written from inside the container stay owned by the host dev user. Standard Linux pain point — fixed once. |
| Tools | `git`, `vim`, `jq`, `curl`, `less` | A dev shell that's actually usable when you `make shell` |
| Debugger | `vsdbg` pre-installed at `/vsdbg` | VS Code / Rider attach without a 30-second download each time |
| `dotnet-ef` | Installed as user tool | Migrations run inside the container with no host .NET install needed |
| Fonts | Inter installed system-wide | Report cards render identically in dev and prod |
| Entrypoint | None | The compose file controls the command — same image runs `watch`, `test`, `ef migrations`, ad-hoc shells |

### docker-compose.dev.yml — committed, team-shared dev config

This file is **committed to the repo**, unlike the gitignored override pattern. Every dev gets the same setup. Personal tweaks go into a `docker-compose.override.yml` layered on top (still gitignored, but rarely needed now).

```yaml
# docker-compose.dev.yml
# Dev-mode API: source-mounted, watch-enabled, debugger-ready.
# Use:  docker compose -f docker-compose.yml -f docker-compose.dev.yml up
# Or:   make dev   (which sets COMPOSE_FILE for you)

name: soma

services:
  api:
    build:
      context: .
      dockerfile: docker/api.dev.Dockerfile
      args:
        # Pulled from .env; default 1000 matches most Linux desktop installs.
        USER_ID: ${HOST_UID:-1000}
        GROUP_ID: ${HOST_GID:-1000}
    container_name: soma-api-dev
    command:
      - dotnet
      - watch
      - --project
      - src/Soma.Api/Soma.Api.csproj
      - run
      - --no-launch-profile
      - --no-hot-reload          # full restart on change; hot-reload is flaky with DI registrations
      - --urls
      - http://+:8080
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      # All Connection/JWT/Mpesa/AT/Resend vars inherited from docker-compose.yml.
      # Override only the dev-specific ones here:
      DOTNET_USE_POLLING_FILE_WATCHER: "true"
      Logging__LogLevel__Default: Debug
      Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command: Information
    ports:
      - "127.0.0.1:5000:8080"
    volumes:
      # Source mount — the heart of hot reload.
      # `:cached` consistency mode dramatically speeds up macOS Docker Desktop.
      # On Linux it's a no-op (always consistent).
      - .:/src:cached

      # Per-container caches in named volumes for speed and to avoid leaking
      # host's NuGet/tools state into the container.
      - dev-nuget:/home/soma/.nuget/packages
      - dev-tools:/home/soma/.dotnet/tools

      # Persisted app state (same as prod compose)
      - api-uploads:/app/uploads
      - api-keys:/app/data-protection-keys

      # NEVER mount bin/obj from host — IDE artifacts collide with container builds.
      # The exclusion is enforced by these anonymous volumes shadowing the source mount.
      - /src/src/Soma.Api/bin
      - /src/src/Soma.Api/obj
    working_dir: /src
    # tty + stdin_open keep `dotnet watch` happy with terminal output
    tty: true
    stdin_open: true

volumes:
  dev-nuget:
  dev-tools:
```

**Notes:**

- **`-f docker-compose.yml -f docker-compose.dev.yml`** order matters. The dev file's `api` service definition merges over the base. Build args, command, and ports get replaced; environment variables and volumes get merged.
- **Anonymous volumes shadowing `bin/` and `obj/`** is the fix for the classic "my IDE's Windows-built binaries are inside the Linux container" problem. The container compiles into its own isolated `bin`/`obj` dirs that the host never sees.
- **`--no-hot-reload`** forces a full process restart on file changes. .NET 8's hot reload is genuinely good for view/static content but routinely breaks DI registrations, EF model changes, and validator wiring — exactly the things you change most often. The 3-second cold restart is more reliable.
- **`Logging__LogLevel__...Database.Command: Information`** turns on EF query logging in dev. You'll see every SQL statement. Invaluable for debugging tenant query filters and N+1 issues. Never enable this in production — it floods logs.

### VS Code remote debugging

Add to `.vscode/launch.json`:

```jsonc
{
  "version": "0.2.0",
  "configurations": [
    {
      "name": "Attach to Docker (Soma.Api)",
      "type": "coreclr",
      "request": "attach",
      "processName": "Soma.Api",
      "pipeTransport": {
        "pipeProgram": "docker",
        "pipeArgs": ["exec", "-i", "soma-api-dev"],
        "debuggerPath": "/vsdbg/vsdbg",
        "quoteArgs": false
      },
      "sourceFileMap": {
        "/src": "${workspaceFolder}"
      },
      "justMyCode": false,
      "symbolOptions": {
        "searchMicrosoftSymbolServer": false
      }
    }
  ]
}
```

For Rider / IntelliJ: add a remote debug configuration pointing at `localhost:<random>` with the same `docker exec` pipe to `/vsdbg/vsdbg`.

Breakpoints in your editor → hit during a request to `kilimani.lvh.me:5000`. Source mapping works because the container path `/src` is your repo root.

### .env additions for dev mode

Add to `.env.example` (and your local `.env`):

```bash
# ============================================================================
# Dev mode — host UID/GID for non-root container user.
# Linux: run `id -u` and `id -g` to get yours.
# macOS / Windows Docker Desktop: leave as 1000.
# ============================================================================
HOST_UID=1000
HOST_GID=1000
```

### Updated Makefile — dev as a first-class mode

Replace the previous Makefile with this. `make dev` is now the headline command.

```makefile
# Makefile

.DEFAULT_GOAL := help
SHELL := /bin/bash

# Compose file selection. `make dev` adds the dev overlay.
COMPOSE_BASE := -f docker-compose.yml
COMPOSE_DEV  := $(COMPOSE_BASE) -f docker-compose.dev.yml

help: ## Show this help
	@grep -E '^[a-zA-Z_-]+:.*?## .*$$' $(MAKEFILE_LIST) | \
		awk 'BEGIN {FS = ":.*?## "}; {printf "  \033[36m%-20s\033[0m %s\n", $$1, $$2}'

# -------- Dev mode (default for active development) ----------

dev: ## Start dev stack (watch + debugger) — PRIMARY command for development
	docker compose $(COMPOSE_DEV) up -d
	@echo ""
	@echo "  Soma dev stack is up:"
	@echo "    API:       http://localhost:5000  (also http://kilimani.lvh.me:5000)"
	@echo "    Swagger:   http://localhost:5000/swagger"
	@echo "    Postgres:  localhost:5432  (user: soma_admin)"
	@echo "    Redis:     localhost:6379"
	@echo ""
	@echo "  Live logs:   make logs"

dev-logs: ## Tail dev API logs (shows dotnet watch output)
	docker compose $(COMPOSE_DEV) logs -f api

dev-down: ## Stop the dev stack
	docker compose $(COMPOSE_DEV) down

dev-rebuild: ## Rebuild dev API image (after Dockerfile changes)
	docker compose $(COMPOSE_DEV) build --no-cache api
	docker compose $(COMPOSE_DEV) up -d api

# -------- Prod-shape local run (for smoke tests, image-size checks) ----------

up: ## Start prod-shape stack (uses production Dockerfile)
	docker compose $(COMPOSE_BASE) up -d

down: ## Stop the prod-shape stack
	docker compose $(COMPOSE_BASE) down

# -------- Shared commands (work in either mode) ----------

logs: dev-logs ## Alias: tail API logs

nuke: ## Stop EVERYTHING and DELETE ALL DATA
	docker compose $(COMPOSE_DEV) down -v
	@echo "All data wiped. Next 'make dev' starts fresh."

shell: ## Bash inside the running API container
	docker compose $(COMPOSE_DEV) exec api bash

psql: ## psql into soma as soma_admin
	docker compose exec postgres psql -U soma_admin -d soma

psql-app: ## psql as soma_app (RLS-subject) — for tenant isolation debugging
	docker compose exec postgres psql -U soma_app -d soma

migrate: ## Apply EF Core migrations (uses dev container — has dotnet-ef installed)
	docker compose $(COMPOSE_DEV) exec api dotnet ef database update \
		--project src/Soma.Infrastructure \
		--startup-project src/Soma.Api

migrate-new: ## Create a new migration. Usage: make migrate-new NAME=AddStudentsTable
	@if [ -z "$(NAME)" ]; then echo "Usage: make migrate-new NAME=YourMigrationName"; exit 1; fi
	docker compose $(COMPOSE_DEV) exec api dotnet ef migrations add $(NAME) \
		--project src/Soma.Infrastructure \
		--startup-project src/Soma.Api

migrate-script: ## Generate idempotent SQL migration script (for prod review)
	docker compose $(COMPOSE_DEV) exec api dotnet ef migrations script \
		--idempotent \
		--project src/Soma.Infrastructure \
		--startup-project src/Soma.Api \
		--output /src/migration.sql
	@echo "Written to ./migration.sql"

seed: ## Run the seeder
	docker compose $(COMPOSE_DEV) exec api dotnet run --project src/Soma.Api -- seed

test: ## Run all tests in the dev container
	docker compose $(COMPOSE_DEV) exec api dotnet test

ps: ## Show container status
	docker compose $(COMPOSE_DEV) ps

.PHONY: help dev dev-logs dev-down dev-rebuild up down logs nuke shell psql psql-app \
        migrate migrate-new migrate-script seed test ps
```

### Updated first-run checklist

```bash
git clone <repo>
cd soma
cp .env.example .env
# Edit .env: generate JWT keys, set passwords, paste Daraja sandbox keys
# On Linux: set HOST_UID=$(id -u) and HOST_GID=$(id -g) in .env

make dev                       # Postgres + Redis + dev API (with watch) up
make migrate                   # Apply schema
make seed                      # System roles, permissions, tiers, dev school
open http://kilimani.lvh.me:5000/swagger
```

Now editing any `.cs` file triggers a rebuild inside the container in ~2 seconds; the API restarts automatically. Set breakpoints in VS Code, attach via the launch config above, and step through requests as they happen.

### When to use prod-shape (`make up`) vs dev (`make dev`)

| Use `make dev` for... | Use `make up` for... |
|---|---|
| Daily feature work | Pre-PR smoke test on the prod image |
| Debugging with breakpoints | Verifying the production image still builds |
| EF migrations and seeding | Checking image size hasn't ballooned |
| Anything iterative | Reproducing a prod-only bug (locale, fonts, startup order) |

Default to `make dev`. Touch `make up` once per feature, right before pushing.

### Postgres init scripts

Postgres runs files in `/docker-entrypoint-initdb.d/` on first start, in alphabetical order. After the first start, they don't run again — delete the volume to re-init.

**`docker/postgres/01-create-roles.sql`**

```sql
-- Application role: subject to RLS, used by API runtime
CREATE ROLE soma_app LOGIN PASSWORD :'soma_app_password';

-- Platform role: BYPASSRLS for super-admin operations and cross-school jobs
CREATE ROLE soma_platform LOGIN PASSWORD :'soma_platform_password' BYPASSRLS;

-- Migrations role is the superuser POSTGRES_USER (soma_admin) — already exists.
-- It bypasses RLS by default and owns the schema.

-- Grant connect on databases (created by next script)
\echo 'Roles created. Database grants happen after database creation.'
```

Wait — the file above uses `psql` variables (`:'name'`) which aren't substituted by the entrypoint. Use the environment-variable form instead:

```sql
-- 01-create-roles.sql — runs as superuser
-- Passwords are read from environment variables passed through docker-compose
\set soma_app_password `echo "$SOMA_APP_PASSWORD"`
\set soma_platform_password `echo "$SOMA_PLATFORM_PASSWORD"`

CREATE ROLE soma_app LOGIN PASSWORD :'soma_app_password';
CREATE ROLE soma_platform LOGIN PASSWORD :'soma_platform_password' BYPASSRLS;
```

**`docker/postgres/02-create-extensions.sql`**

```sql
-- Extensions needed across all Soma databases
-- Applied to the 'postgres' default database; we'll apply per-DB in script 03
\echo 'Extensions will be created per database in 03-create-databases.sql'
```

**`docker/postgres/03-create-databases.sql`**

```sql
-- Create the application database
CREATE DATABASE soma OWNER soma_admin;
CREATE DATABASE soma_hangfire OWNER soma_admin;

-- Switch into soma and set up extensions + grants
\c soma

CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS pg_trgm;       -- fuzzy text search for student name lookup
CREATE EXTENSION IF NOT EXISTS citext;        -- case-insensitive text (email columns)

-- soma_admin already owns the database (and all tables it creates via migrations).
-- soma_app and soma_platform get table-level grants AFTER migrations run.
-- The migration role grants table privileges as part of every migration that creates a table.

GRANT CONNECT ON DATABASE soma TO soma_app, soma_platform;
GRANT USAGE ON SCHEMA public TO soma_app, soma_platform;

-- Default privileges for future tables (created by migrations)
ALTER DEFAULT PRIVILEGES FOR ROLE soma_admin IN SCHEMA public
    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO soma_app, soma_platform;
ALTER DEFAULT PRIVILEGES FOR ROLE soma_admin IN SCHEMA public
    GRANT USAGE, SELECT ON SEQUENCES TO soma_app, soma_platform;

-- Hangfire database — only soma_admin needs access (the API uses admin creds for Hangfire)
\c soma_hangfire
GRANT CONNECT ON DATABASE soma_hangfire TO soma_admin;
```

**Critical:** `soma_app` is subject to RLS by default (no `BYPASSRLS`). This is the foundation of Layer 3 tenancy enforcement (§5). If RLS policies aren't yet defined on a table, queries against it will return zero rows for `soma_app` — fail-closed, which is the right default for a multi-tenant system.

### .env.example — committed template

```bash
# docker-compose reads this file from the repo root automatically.
# Copy to .env and fill in real values. .env is gitignored.

# ============================================================================
# Postgres
# ============================================================================
POSTGRES_ADMIN_PASSWORD=change-me-admin-pwd
POSTGRES_APP_PASSWORD=change-me-app-pwd
POSTGRES_PLATFORM_PASSWORD=change-me-platform-pwd

# ============================================================================
# Redis
# ============================================================================
REDIS_PASSWORD=change-me-redis-pwd

# ============================================================================
# JWT signing keys (32+ bytes; HS256)
# Generate with: openssl rand -base64 64
# ============================================================================
JWT_SCHOOL_KEY=replace-with-64-byte-base64-secret
JWT_PLATFORM_KEY=replace-with-DIFFERENT-64-byte-base64-secret

# ============================================================================
# M-Pesa Daraja (sandbox)
# Register at: https://developer.safaricom.co.ke
# ============================================================================
MPESA_CONSUMER_KEY=
MPESA_CONSUMER_SECRET=
MPESA_PASSKEY=
# For local testing, expose via ngrok and put the public URL here
MPESA_CALLBACK_BASE_URL=https://your-ngrok-id.ngrok-free.app

# ============================================================================
# Africa's Talking (sandbox)
# ============================================================================
AT_USERNAME=sandbox
AT_API_KEY=
AT_SENDER_ID=SOMA

# ============================================================================
# Resend
# ============================================================================
RESEND_API_KEY=

# ============================================================================
# pgAdmin (only used if --profile with-pgadmin)
# ============================================================================
PGADMIN_PASSWORD=dev
```

**Rules:**

- `.env` is **gitignored**. `.env.example` is committed. New env vars get added to both.
- JWT keys: generate with `openssl rand -base64 64` — never type one by hand. The two JWT keys **must differ** (see §6).
- Never put production secrets in `.env`. Production uses the hosting platform's secret manager (Azure Key Vault, Railway secrets, etc.).

### Subdomain testing locally

`lvh.me` is a public DNS that resolves all subdomains to `127.0.0.1`. No `/etc/hosts` editing required.

```
http://kilimani.lvh.me:5000/students    → resolves to kilimani.lvh.me → 127.0.0.1:5000
http://admin.lvh.me:5000/platform/...   → resolves to admin.lvh.me   → 127.0.0.1:5000
```

The `TenantResolutionMiddleware` (§5) extracts the subdomain (`kilimani`, `admin`) from the `Host` header. Set `BaseDomain=lvh.me` and `BaseDomainParts=2` in env (already in the compose file).

For M-Pesa callbacks during local dev, the public callback URL must reach your machine. Use ngrok:

```bash
ngrok http 5000
# → https://abc-123.ngrok-free.app
```

Set `MPESA_CALLBACK_BASE_URL=https://abc-123.ngrok-free.app` in `.env` and restart the API. Daraja will POST to your local container via ngrok.

### Production differences

`docker-compose.prod.yml` exists for CI smoke tests and reference, **not** as the production deployment artifact. Production runs the same image, but:

- **Postgres** is managed (Azure Database for PostgreSQL, AWS RDS, or DigitalOcean Managed PG) — not in a container. State in containers is a known anti-pattern.
- **Redis** is managed (Upstash, Azure Cache for Redis, ElastiCache).
- **The API image** is deployed to the hosting platform (Azure App Service, Railway, Render). One image, one container per replica.
- **Secrets** come from the platform's secret manager, not `.env`.
- **The data protection keys volume** (`/app/data-protection-keys`) is critical — without it, encrypted M-Pesa credentials become unreadable on restart. In production, persist this to a managed volume or use the platform's persistent storage. On Azure App Service, use App Service's built-in `/home` persistent mount.
- **TLS terminates at the load balancer / reverse proxy** (Cloudflare, Azure Front Door). The container speaks plain HTTP on 8080. Never expose the container's port directly to the internet.

### Image size and pull time

Target: < 300 MB compressed for the runtime image. Check with:

```bash
docker images soma-api
docker history soma-api          # see layer breakdown
```

If it creeps over 400 MB, something has been pulled in by mistake. The biggest legitimate consumers are the .NET runtime (~200 MB) and the Inter fonts (~5 MB). Anything else needs justification.

### Common pitfalls

| Symptom | Cause | Fix |
|---|---|---|
| `api` exits with "connection refused" on first start | API started before Postgres was ready | Healthchecks in compose; verify `depends_on: condition: service_healthy` |
| Tenant queries return zero rows even though data exists | `soma_app` role can't see rows because RLS isn't enabled but `BYPASSRLS` is also missing | This is correct behaviour — add the RLS policy for that table |
| Hot reload not picking up file changes (Windows/WSL2/macOS) | File system event propagation doesn't cross Docker boundaries reliably | Use the override file's `DOTNET_USE_POLLING_FILE_WATCHER=true` |
| Migrations fail with "permission denied for table" | Migration is using `soma_app` instead of `soma_admin` | Check `ConnectionStrings__SomaMigrations` is the one used by `dotnet ef` |
| QuestPDF renders boxes instead of letters | Inter font not installed in container | Confirm `COPY docker/fonts/` and `fc-cache -f` ran during build |
| M-Pesa callbacks don't arrive | Callback URL points at localhost (not reachable from Safaricom) | Use ngrok and update `MPESA_CALLBACK_BASE_URL` |
| `docker compose up` says "port already in use" | Native Postgres/Redis running on host | Stop host services or remap ports in `docker-compose.override.yml` (gitignored personal layer) |
| Data wiped after `down` | Used `docker compose down -v` which removes volumes | Use plain `down`; `-v` is for the nuke command |


## 18. Build Order

Build in this sequence. **Do not skip ahead.** Each step depends on the previous ones being correct.

| # | Step | Outcome |
|---|---|---|
| 1 | Solution scaffold, `Soma.Api` boots, `GET /health/live` returns 200 | Project structure exists |
| 2 | Docker Compose: Postgres + Redis + app container, all healthy (see §17 for the exact setup) | Local dev environment works |
| 3 | EF Core + initial migration: `schools`, `users`, `roles`, `permissions`, `role_permissions`, `school_memberships`, `subscription_tiers`, `school_subscriptions` | DB scaffolded |
| 4 | Seeder: 10 system roles, all permissions, role_permission mappings, 3 subscription tiers, one test school + owner | DB populated for dev |
| 5 | `TenantResolutionMiddleware`: hit `kilimani.lvh.me:5000/health/live` → `CurrentSchool` resolved | Layer 1 of tenancy works |
| 6 | EF query filters on `ITenantScoped` entities + integration test: cross-tenant student fetch returns 404 | Layer 2 of tenancy works |
| 7 | Postgres RLS migration + `TenantSessionInterceptor` + test: raw query without session var returns 0 rows | Layer 3 of tenancy works |
| 8 | School JWT auth scheme + `POST /auth/login` + `POST /auth/refresh` + `POST /auth/switch-school` | School users can authenticate |
| 9 | Platform JWT auth scheme + `POST /platform/auth/login` + super_admin seeded | Platform admin can authenticate |
| 10 | Authorization policies generated from `SomaPermissions`/`SomaFeatures` registries; `SubdomainMatch` policy | RBAC enforced on endpoints |
| 11 | `AuditInterceptor` + `AuditLogInterceptor` + `IAuditService` + `GET /audit-log` | Auditing baseline + business audit |
| 12 | `IStorageService` with local + R2 impls; `POST /schools/me/logo` works | File uploads work |
| 13 | Hangfire wired (Postgres storage); `/hangfire` dashboard accessible to super_admin | Background jobs platform ready |
| 14 | QuestPDF integration; one test PDF document renders | PDF platform ready |
| 15 | **First real module: Identity** — full users CRUD, role assignment, invite flow | User management complete |
| 16 | **Onboarding wizard endpoints** — school registration, owner setup, branding, initial config | New schools can onboard |
| 17 | **Students module** (the canonical reference module) — full CRUD, photo upload, search, transfer | First real feature shipped |
| 18 | **Fees module** + Daraja integration: fee structures, assignments, STK Push, callback handler, reconciliation job | Payments work end-to-end |
| 19 | **Academics module**: exams, marks entry, grading systems (8-4-4 + CBC), positions | Marks captured |
| 20 | **Report Cards module**: generation orchestration, Hangfire job, PDF document, signed URL retrieval | Report cards generated |
| 21 | **Attendance module**: daily attendance, calendar views, per-class registers | Attendance tracked |
| 22 | **Timetable module**: timetable builder, period slots, teacher schedule export | Timetables published |
| 23 | **Communications module**: SMS templates, bulk SMS via Hangfire, delivery reports | Schools can message guardians |
| 24 | **Billing module**: subscription renewal, M-Pesa subscription payment flow, grace period | Schools billed monthly |
| 25 | **Platform admin** module: school list, suspend, impersonate, usage stats, content management | You can support customers |
| 26 | **Analytics module** (Pro tier only): fee collection charts, attendance trends, performance dashboards | Pro tier delivers value |
| 27 | Sentry integration; structured logging to Seq/Better Stack; alert routing | Observability live |
| 28 | Load tests against staging (k6); fix N+1 queries and slow endpoints | Performance validated |
| 29 | Penetration test pass (tenant isolation, auth bypass attempts, SQL injection, XSS in PDF) | Security validated |
| 30 | Production deployment + DNS + SSL + first paying school | Launch |

### Frontend dependencies on backend

The frontend (Nuxt 3) consumes this backend via REST + OpenAPI client (generated from Swagger). It can be developed in parallel from step 15 onward.

---

## 19. Engineering Rules — Always Follow

These rules are checked in code review. PRs violating any of them are rejected.

### Architectural

- ✅ Modules **never** reference each other directly. Use `Soma.Common.Abstractions` interfaces + DI.
- ✅ Controllers **never** access `DbContext`. Always go through a service.
- ✅ Services **never** return entities. Always return DTOs (use `From()` factory).
- ✅ Services **never** accept entities as parameters. Always accept DTOs or primitives.
- ❌ No `MediatR`, no `AutoMapper`, no CQRS at MVP.
- ❌ No GraphQL.
- ❌ No raw SQL except in migrations and audit-log JSONB queries.
- ❌ No `IgnoreQueryFilters()` outside `PlatformDbContext` and explicit cross-tenant jobs.

### Data

- ✅ Every tenant-scoped entity implements `ITenantScoped`.
- ✅ Every mutable entity has `RowVersion`.
- ✅ Money is `decimal`. Never `double`/`float`.
- ✅ Timestamps are `DateTimeOffset` in UTC. Dates without time are `DateOnly`.
- ✅ Enums stored as strings (`HasConversion<string>()`).
- ✅ All FK relationships configured with explicit `OnDelete` behaviour.
- ✅ Soft delete is the default; hard delete requires explicit justification.
- ✅ All ID columns are `Guid` (UUID v7 generated by application).

### Auth & RBAC

- ✅ Every school-tier controller has `[Authorize(AuthenticationSchemes = "SchoolScheme", Policy = "SubdomainMatch")]`.
- ✅ Every platform-tier controller has `[Authorize(AuthenticationSchemes = "PlatformScheme")]`.
- ✅ Every endpoint stacks `Feature:` + `Permission:` policies as needed.
- ✅ Permissions resolved at login, embedded in JWT. **No DB lookups for permissions per request.**
- ✅ Feature gates use `feature:xxx` claims, not tier name checks. **Never** `if (tier == "pro")`.
- ✅ Access tokens 15min; refresh tokens 7 days, rotated on use, school-bound.
- ✅ Impersonation tokens 15min, non-refreshable, banner + audit + notification.

### Background jobs

- ✅ Every job is **idempotent**.
- ✅ Every job class has `[AutomaticRetry]` configured.
- ✅ Every job sets school scope explicitly via `_schoolHolder.SetScope(schoolId)` before DB access.
- ✅ Hangfire timezone for recurring jobs is `Africa/Nairobi`.
- ❌ No synchronous bulk operations (SMS, PDF, email) inside an HTTP request.

### Integrations

- ✅ M-Pesa callback endpoints **always return 200 with `ResultCode: 0`**.
- ✅ `CheckoutRequestID` is the M-Pesa idempotency key (UNIQUE constraint).
- ✅ SMS messages use templates from `SmsTemplates.cs` constants — never inline strings.
- ✅ All outbound HTTP uses Polly retry + circuit breaker.
- ✅ Per-school M-Pesa credentials are encrypted with `IDataProtector`.
- ✅ Phone numbers normalised through `KenyanPhone.Normalize` at the boundary.

### File storage

- ✅ Keys follow `{type}/{schoolId}/...` convention.
- ✅ Validate both MIME and extension on upload.
- ✅ Delete old file before replacing.
- ✅ Sensitive files (report cards, statements) served via signed URLs, never public.

### Auditing & logging

- ✅ `AuditLogInterceptor` is registered globally; every mutation is logged.
- ✅ Business-meaningful mutations also call `IAuditService.LogAsync` explicitly.
- ✅ `Sanitiser.Sanitise()` applied to anything containing PII before logging.
- ✅ Every log entry has structured `school_id`, `user_id`, `correlation_id`.
- ❌ **Never** log: passwords, JWTs, M-Pesa credentials, national IDs.

### Validation & errors

- ✅ Every Create/Update DTO has a FluentValidation validator.
- ✅ All errors flow through `ExceptionHandlingMiddleware` → RFC 7807 ProblemDetails.
- ✅ 404 used for both "not found" and "no permission to view" (don't leak existence).
- ✅ 402 used for feature-gate failures with `X-Upgrade-Feature` header.

### Testing

- ✅ Tenant isolation tests are mandatory for every new tenant-scoped module.
- ✅ Integration tests for: happy path, 404, 401, 403, 402, validation error.
- ✅ M-Pesa callback handler has tests for: success, failure, unmatched, retry (idempotency).
- ✅ Concurrency conflict tests for high-contention entities (fees, marks).

### Code style

- ✅ `async`/`await` throughout. Never `.Result` or `.Wait()`.
- ✅ `CancellationToken` on every async method.
- ✅ `var` for local variables when type is obvious; explicit type when not.
- ✅ Records for DTOs and value objects; classes for entities.
- ✅ File-scoped namespaces.
- ✅ One public class per file.
- ✅ `Soma.Modules.{Name}` for module namespaces.

### Documentation

- ✅ Every public service interface has XML doc comments.
- ✅ Every new module updates this prompt.md with any pattern-deviating decisions.
- ✅ Every migration has a comment block explaining intent.
- ✅ M-Pesa, SMS, RLS-bypass code paths have inline comments referencing this document.

---

## Appendix A — Naming Conventions

| Element | Convention | Example |
|---|---|---|
| Project | `Soma.{Layer}.{Module}` | `Soma.Modules.Students` |
| Namespace | matches project + folder | `Soma.Modules.Students.Services` |
| Entity | PascalCase singular | `Student`, `FeeAssignment` |
| Table | snake_case plural | `students`, `fee_assignments` |
| Column | snake_case | `admission_number`, `created_at` |
| DTO | `{Verb}{Entity}Dto` | `CreateStudentDto`, `StudentResponseDto` |
| Service | `I{Entity}Service` / `{Entity}Service` | `IStudentService` |
| Controller | `{Entity}sController` | `StudentsController` |
| Job | `{Verb}{Object}Job` | `GenerateReportCardJob` |
| Permission | `{module}.{action}` | `students.read`, `fees.mpesa.initiate` |
| Feature | `feature:{module}` | `feature:students`, `feature:analytics` |
| Route | kebab-case, plural | `/students`, `/fee-assignments`, `/mpesa/stk-push` |

---

## Appendix B — Glossary

| Term | Meaning |
|---|---|
| **Tenant** | A school in the system; isolated by `school_id` |
| **Membership** | The link between a user and a school with a specific role |
| **System role** | A role with `school_id = NULL`, shared across all schools |
| **Custom role** | A role with `school_id` set, scoped to one school |
| **Feature** | A capability gated by subscription tier; carried as a JWT claim |
| **Permission** | A capability gated by role/user grant; carried as a JWT claim |
| **STK Push** | M-Pesa Lipa Na M-Pesa Online — initiates a payment prompt on user's phone |
| **C2B** | Customer-to-business M-Pesa payment via Paybill or Till |
| **EAT** | East Africa Time, UTC+3, no DST |
| **KDPA** | Kenya Data Protection Act 2019 |
| **8-4-4** | Legacy Kenyan education system (being phased out) |
| **CBC** | Competency-Based Curriculum — current Kenyan system |
| **RLS** | Row-Level Security (Postgres feature) |
| **HOD** | Head of Department |

---

## Appendix C — Open Questions / TBD

These are decisions deferred until needed. Do not implement speculatively.

- [ ] Multi-region read replicas — defer until > 200 active schools
- [ ] Multi-currency support — currently KES only
- [ ] Per-tenant database isolation — only if a regulated customer demands it
- [ ] WebSocket / real-time notifications — currently polling; revisit at 50+ schools
- [ ] Mobile app (Flutter) — backend is API-ready; mobile is a separate roadmap item
- [ ] Public API for third-party integrations — design when first integration partner appears
- [ ] AI features (auto-grade, predictive analytics) — Pro+ tier, post-launch

---

## Document History

| Version | Date | Notes |
|---|---|---|
| v1.0 | 2026-05-11 | Initial .NET 8 architecture, ported from v44.0 NestJS prompt |

---

**End of master prompt. When in doubt, ask before deviating.**