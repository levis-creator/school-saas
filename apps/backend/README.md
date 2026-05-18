# Soma backend

ASP.NET Core API for [Soma](../../prompt.md) — a multi-tenant school management SaaS for Kenyan schools.

All 16 phases of the build plan are shipped, with 108 integration tests green. See [Phases shipped](#phases-shipped) at the bottom for the full breakdown. For production cut-over, see [LAUNCH.md](LAUNCH.md).

## Stack

- **.NET 10 LTS** — see [`global.json`](global.json). Note: the spec in [prompt.md §4](../../prompt.md) targets .NET 8; the project was bumped to 10 with user authorization (saved as `project_dotnet_version` memory).
- **PostgreSQL 15** as the only durable store. Hangfire reuses the same Postgres.
- **Redis 7** for the force-refresh JWT side channel (§6). Optional in dev.
- **EF Core 10** code-first with snake_case naming, global tenant + soft-delete filters, and `xmin` row versioning.
- **Testcontainers** for integration tests — every test run spins up its own Postgres + Redis.

## Layout

```
apps/backend/
├── Soma.sln
├── docker-compose.yml                ← Postgres + Redis + Seq + Mailpit
├── LAUNCH.md                         ← production cut-over checklist (Phase 16)
├── openapi/v1.json                   ← OpenAPI 3.1 snapshot, auto-refreshed by tests
├── scripts/snapshot-openapi.sh       ← manual snapshot regen (CI also runs it via test)
├── tools/rls-migrations/             ← generator helpers for RLS DDL
├── db/init/                          ← Postgres init scripts for docker compose
├── src/
│   ├── Soma.Api/                     ← ASP.NET Core host, middleware, Program.cs
│   ├── Soma.Common/                  ← shared kernel (abstractions, auth, features, permissions, utils)
│   ├── Soma.Infrastructure/          ← persistence, auth, interceptors, storage, jobs, observability, M-Pesa, SMS, PDF
│   ├── Soma.Modules.Identity/        ← users, schools, onboarding, auth (Phase 5–6)
│   ├── Soma.Modules.Audit/           ← audit log entity + controller (Phase 4)
│   ├── Soma.Modules.Students/        ← canonical reference module (Phase 6)
│   ├── Soma.Modules.Fees/            ← fee structures, assignments, payments, M-Pesa (Phase 8)
│   ├── Soma.Modules.Academics/       ← exams, marks, grading, report-card PDFs (Phase 9)
│   ├── Soma.Modules.Attendance/      ← attendance records (Phase 10)
│   ├── Soma.Modules.Timetable/       ← class & teacher timetables (Phase 10)
│   ├── Soma.Modules.Communications/  ← SMS templates, delivery reports (Phase 11)
│   ├── Soma.Modules.Billing/         ← subscription tier changes, invoices (Phase 12)
│   ├── Soma.Modules.Platform/        ← /platform/schools, stats, impersonation (Phase 13)
│   └── Soma.Modules.Analytics/       ← Pro-tier dashboard aggregates (Phase 14)
└── tests/
    ├── Soma.Api.IntegrationTests/    ← 108 tests, Testcontainers-backed
    └── load/                         ← k6 load profiles (Phase 16)
```

Reference graph (enforced by `.csproj`): `Common ← Modules.* ← Infrastructure ← Api`. Modules never reference each other directly; shared cross-cutting types live in `Soma.Common`.

## Local dev

### Prerequisites

- .NET 10 SDK
- Docker (rootful or rootless)
- `dotnet-ef` global tool: `dotnet tool install --global dotnet-ef --version 10.0.x`

### First-time setup

Two ways to run the backend locally. **Host-run** (default) — fastest iteration loop, run the API directly with `dotnet run`. **Full-compose** — every service including the API runs in containers, no .NET SDK or `dotnet-ef` tool needed on the host.

> Compose lives at the repo root (`/docker-compose.yml`) — it orchestrates the full Soma stack (backend + Nuxt apps), not just the backend. Run every `docker compose …` command from the repo root.

#### Option A — host-run (recommended for active development)

```bash
# from the repo root
docker compose up -d postgres redis seq mailpit
cd apps/backend
dotnet ef database update \
  --project src/Soma.Infrastructure \
  --startup-project src/Soma.Api \
  --context SomaDbContext \
  --connection "Host=localhost;Port=5432;Database=soma;Username=soma_admin;Password=soma_admin_pw"
dotnet run --project src/Soma.Api
```

#### Option B — full-compose

```bash
# from the repo root
docker compose --profile app up -d --build
docker compose logs -f api          # tail the API as it boots + seeds
```

The `app` profile adds: a one-shot `migrations` container that applies pending migrations against the `soma_admin` connection, an `api` container built from the multi-stage [`Dockerfile`](Dockerfile), and a `platform-admin` container built from [`apps/platform-admin/Dockerfile`](../platform-admin/Dockerfile). Compose waits for Postgres + Redis to be healthy and for `migrations` to exit successfully before starting `api`; `platform-admin` then starts after `api` is up.

```bash
docker compose stop api migrations   # keep infra + platform-admin running
```

To re-run migrations on demand (e.g. after `git pull` brings in new ones):

```bash
docker compose --profile app run --rm migrations
```

`SystemSeeder` runs on startup in Development and is idempotent:

- 10 system roles, all permissions, role↔permission mappings
- 3 subscription tiers (Starter / Growth / Pro) with prices in DB, never hardcoded
- 5 platform roles, one super-admin platform user
- One dev school `kilimani` on `lvh.me` with an active owner (`owner@kilimani.local` / `change-me-in-prod`)

### URLs

- `http://localhost:5000/` — redirects to `/swagger` in Development
- `http://localhost:5000/swagger` — Swagger UI
- `http://localhost:5000/openapi/v1.json` — native OpenAPI 3.1 document
- `http://kilimani.lvh.me:5000/health/live` — health probe with tenant resolved
- `http://localhost:5341` — Seq log dashboard
- `http://localhost:8025` — Mailpit inbox

The reserved subdomains `admin`, `api`, `www`, `help`, `app`, `status` pass through tenant resolution unchanged; everything else resolves a school (or 404s).

### Running tests

```bash
dotnet test Soma.sln
```

The integration suite uses Testcontainers (`postgres:15` + `redis:7-alpine`); no compose stack needed. Each collection brings up its own ephemeral containers and tears them down. xunit parallelism is locked off at the assembly level — all 108 tests share one seeded Postgres fixture, so they run serially in ~40s.

A side-effect of running the suite: [`OpenApiSnapshotTests`](tests/Soma.Api.IntegrationTests/OpenApiSnapshotTests.cs) refreshes [`openapi/v1.json`](openapi/v1.json) from the live spec and fails loudly if a known controller has gone missing.

### Load tests

The Phase 16 k6 profile at [`tests/load/login_and_list.js`](tests/load/login_and_list.js) ramps to 200 VUs against the login → list-students path with SLO thresholds wired as k6 assertions (p95 login < 600 ms, p95 students < 400 ms, errors < 1 %). See [`tests/load/README.md`](tests/load/README.md) for invocation.

### Adding a new module

`Soma.Modules.Students` is the canonical reference (§8). Copy its shape exactly:

```
Soma.Modules.{Name}/
├── {Name}Module.cs                   ← AddXxxModule(services)
├── Controllers/{Entity}Controller.cs ← stacked [Authorize(SubdomainMatch)] + Feature + Permission
├── Services/I{Entity}Service.cs      ← interface only; impl lives in Soma.Infrastructure
├── Dtos/                             ← Create / Update / Response / ListItem / domain-specific
├── Entities/{Entity}.cs              ← ITenantScoped + IAuditable + ISoftDeletable + Xmin
├── Configurations/{Entity}Configuration.cs
├── Validators/{Verb}{Entity}DtoValidator.cs
└── Permissions/{Name}Permissions.cs  ← const re-exports from SomaPermissions
```

Steps for a new module called `Foo`:

1. `dotnet new classlib -n Soma.Modules.Foo -o src/Soma.Modules.Foo` (drop `Class1.cs`)
2. Reference `Soma.Common` from the module and `FrameworkReference Microsoft.AspNetCore.App` if it has controllers
3. Add DbSets + configuration assembly call in [`SomaDbContext`](src/Soma.Infrastructure/Persistence/SomaDbContext.cs)
4. Add the module to [`Program.cs`](src/Soma.Api/Program.cs): `.AddFooModule()`
5. Register service implementations in [`AuthServiceCollectionExtensions.AddIdentityServices`](src/Soma.Infrastructure/Auth/AuthServiceCollectionExtensions.cs)
6. Generate the migration: `dotnet ef migrations add Add{Foo}Tables`
7. Generate the RLS migration (separate per §7): `dotnet ef migrations add ExtendRlsTo{Foo}Tables` and hand-write the RLS DDL — see [`20260512090844_EnableRowLevelSecurity.cs`](src/Soma.Infrastructure/Persistence/Migrations/20260512090844_EnableRowLevelSecurity.cs) for the template
8. Add the canonical 6 tests: happy path, 404 cross-tenant, 401 unauthenticated, 403 missing permission, 402 missing feature, 409 concurrency conflict

### Snapshotting the OpenAPI document

The snapshot at [`openapi/v1.json`](openapi/v1.json) is the source of truth for Nuxt's client codegen. It refreshes automatically as a side-effect of `dotnet test` (via [`OpenApiSnapshotTests`](tests/Soma.Api.IntegrationTests/OpenApiSnapshotTests.cs)) and the same test fails if a known controller has been removed.

For manual regeneration without a full test run, [`scripts/snapshot-openapi.sh`](scripts/snapshot-openapi.sh) curls the live `/openapi/v1.json` against a running API.

### Migration workflow

Migrations are **forward-only** in production (§7). Don't `Remove-Migration` once deployed.

```bash
# Generate
dotnet ef migrations add MyChange \
  --project src/Soma.Infrastructure \
  --startup-project src/Soma.Api \
  --context SomaDbContext

# Apply (dev)
dotnet ef database update \
  --project src/Soma.Infrastructure \
  --startup-project src/Soma.Api \
  --context SomaDbContext

# Generate idempotent SQL for production review
dotnet ef migrations script --idempotent --output migration.sql
```

CI emits the idempotent script as a build artifact — promote it to production manually.

## Environment configuration

| Setting | Dev default | Notes |
|---|---|---|
| `ConnectionStrings:Soma` | `soma_app` role | application connections; RLS-subject |
| `ConnectionStrings:SomaPlatform` | `soma_platform` role | platform-admin + onboarding; BYPASSRLS |
| `ConnectionStrings:SomaMigrations` | `soma_admin` role | only used by `dotnet ef` / CI / Hangfire |
| `Jwt:School:Key` | per-env secret | symmetric HS256 key, **must differ** from Platform |
| `Jwt:Platform:Key` | per-env secret | symmetric HS256 key |
| `Redis:ConnectionString` | optional | enables force-refresh middleware |
| `Tenancy:BaseDomain` | `lvh.me` (dev), `soma.co.ke` (prod) | subdomain root |
| `Seed:DevSchoolOwnerEmail` / `Password` | dev defaults | never use in prod |
| `Seed:PlatformSuperAdminEmail` / `Password` | dev defaults | never use in prod |

## Conventions

- One public class per file (§19)
- `async`/`await` throughout; `CancellationToken` on every async method
- Money is `decimal`. Timestamps are `DateTimeOffset` UTC. Dates without time are `DateOnly`.
- Enums stored as strings via `HasConversion<string>()`
- All FK relationships have an explicit `OnDelete` behaviour
- Soft delete is the default; hard delete needs justification
- Controllers never touch `DbContext`; services accept and return DTOs only
- Permissions are JWT claims resolved at login — zero DB lookups per request

## Phases shipped

All 16 phases ship — see [LAUNCH.md](LAUNCH.md) for the production cut-over checklist.

| # | Phase | Where |
|---|---|---|
| 0 | Solution scaffold + docker compose | [`Soma.sln`](Soma.sln), [`docker-compose.yml`](../../docker-compose.yml) |
| 1 | Initial schema + seeder | [`Persistence/Migrations/`](src/Soma.Infrastructure/Persistence/Migrations/), [`Seeders/`](src/Soma.Infrastructure/Persistence/Seeders/) |
| 2 | Three-layer tenancy (subdomain → EF filter → RLS) | [`TenantResolutionMiddleware`](src/Soma.Api/Middleware/TenantResolutionMiddleware.cs), [`SomaDbContext`](src/Soma.Infrastructure/Persistence/SomaDbContext.cs), `EnableRowLevelSecurity` migration |
| 3 | Auth + RBAC (two JWT schemes, policy-based authz, force-refresh) | [`Soma.Infrastructure/Auth/`](src/Soma.Infrastructure/Auth/), [`SubdomainMatchHandler`](src/Soma.Infrastructure/Auth/Authorization/SubdomainMatchHandler.cs), [`ForceRefreshMiddleware`](src/Soma.Api/Middleware/ForceRefreshMiddleware.cs) |
| 4 | Audit, storage, Hangfire, QuestPDF | [`Soma.Modules.Audit/`](src/Soma.Modules.Audit/), [`Storage/`](src/Soma.Infrastructure/Storage/), [`BackgroundJobs/`](src/Soma.Infrastructure/BackgroundJobs/), [`Pdf/`](src/Soma.Infrastructure/Pdf/) |
| 5 | Identity users CRUD + invites | [`Soma.Modules.Identity/`](src/Soma.Modules.Identity/) |
| 6 | Onboarding + Students module | `OnboardingController`, [`Soma.Modules.Students/`](src/Soma.Modules.Students/) |
| 7 | Hardening + OpenAPI snapshot + CI | this README + [`openapi/v1.json`](openapi/v1.json) |
| 8 | Fees + M-Pesa Daraja STK | [`Soma.Modules.Fees/`](src/Soma.Modules.Fees/), [`FakeDarajaClient`](src/Soma.Infrastructure/Fees/FakeDarajaClient.cs) |
| 9 | Academics + Report Cards (QuestPDF) | [`Soma.Modules.Academics/`](src/Soma.Modules.Academics/) |
| 10 | Attendance + Timetable | [`Soma.Modules.Attendance/`](src/Soma.Modules.Attendance/), [`Soma.Modules.Timetable/`](src/Soma.Modules.Timetable/) |
| 11 | Communications (SMS templates, delivery reports) | [`Soma.Modules.Communications/`](src/Soma.Modules.Communications/), [`FakeSmsClient`](src/Soma.Infrastructure/Communications/FakeSmsClient.cs) |
| 12 | Billing — subscription state, tier changes, invoices | [`Soma.Modules.Billing/`](src/Soma.Modules.Billing/) |
| 13 | Platform admin + impersonation (15-min non-refreshable JWT) | [`Soma.Modules.Platform/`](src/Soma.Modules.Platform/) |
| 14 | Analytics (Pro tier) | [`Soma.Modules.Analytics/`](src/Soma.Modules.Analytics/) |
| 15 | Observability — health checks, security headers, log enrichers | [`Observability/`](src/Soma.Infrastructure/Observability/), [`SecurityHeadersMiddleware`](src/Soma.Api/Middleware/SecurityHeadersMiddleware.cs) |
| 16 | Load test + pen test + launch checklist | [`tests/load/`](tests/load/), [`SecurityTests`](tests/Soma.Api.IntegrationTests/SecurityTests.cs), [`LAUNCH.md`](LAUNCH.md) |

### Deferred (stubbed for dev, need real impls before launch)

| What | Where the stub lives | Replace with |
|---|---|---|
| `R2StorageService` | [`Storage/LocalStorageService.cs`](src/Soma.Infrastructure/Storage/LocalStorageService.cs) (used now) | AWS SDK against Cloudflare R2 endpoint |
| Real Daraja HTTP client | [`Fees/FakeDarajaClient.cs`](src/Soma.Infrastructure/Fees/FakeDarajaClient.cs) | OAuth + STK Push + B2C against Safaricom |
| Real Africa's Talking SMS | [`Communications/FakeSmsClient.cs`](src/Soma.Infrastructure/Communications/FakeSmsClient.cs) | AT SMS + delivery-report webhook |
| `IDataProtector` for per-school Daraja / AT creds | not wired | ASP.NET Core data-protection w/ Postgres key store |
| Real email sender | [`Email/LoggingEmailSender.cs`](src/Soma.Infrastructure/Email/LoggingEmailSender.cs) | Resend API client |
| CBC grading | [`Academics/AcademicsService.cs:243`](src/Soma.Infrastructure/Academics/AcademicsService.cs) — falls back to 8-4-4 | CBC scale + competency strands |
| Student photo upload endpoint | column exists; no controller route | `POST /students/{id}/photo` mirroring `/schools/me/logo` |
| Sentry | dropped Phase 15 (NuGet download flaky) | re-add `Sentry.AspNetCore` when network cooperates |
