# Migration: add system_announcements

The `SystemAnnouncement` entity (Soma.Modules.Platform) needs a corresponding
EF Core migration before the content-management feature can run.

## Schema is owned by SomaDbContext

This codebase uses two DbContexts (`SomaDbContext` + `PlatformDbContext`)
against a single Postgres database. **Only `SomaDbContext` owns migrations**;
`PlatformDbContext` reuses the schema with the BYPASSRLS role. The
`SystemAnnouncement` `DbSet` is therefore declared on both contexts but the
migration is generated against `SomaDbContext`.

(If you generate against `PlatformDbContext` you'll get a migration that
tries to create every existing table, because that context has no prior
snapshot. Don't.)

## Generate the migration

```bash
cd apps/backend
dotnet ef migrations add AddSystemAnnouncements \
    --project src/Soma.Infrastructure \
    --startup-project src/Soma.Api \
    --context SomaDbContext \
    --output-dir Persistence/Migrations
```

## Apply

```bash
dotnet ef database update \
    --project src/Soma.Infrastructure \
    --startup-project src/Soma.Api \
    --context SomaDbContext
```

## What the migration produces

A single `system_announcements` table with the following columns:

| Column      | Type                       | Notes                                     |
|-------------|----------------------------|-------------------------------------------|
| id          | uuid                       | PK                                        |
| severity    | varchar(20)                | "Info" \| "Warning" \| "Error"            |
| audience    | varchar(20)                | "All" \| "Schools" \| "Admins"            |
| message     | varchar(500)               | required                                  |
| starts_at   | timestamp with time zone   | required                                  |
| ends_at     | timestamp with time zone   | nullable                                  |
| is_active   | boolean                    | required                                  |
| created_at  | timestamp with time zone   |                                           |
| created_by  | uuid                       | nullable                                  |
| updated_at  | timestamp with time zone   | nullable                                  |
| updated_by  | uuid                       | nullable                                  |
| xmin        | xid                        | Postgres system column (concurrency)      |

Plus an index on `(is_active, audience, starts_at)` — the public read query
filters by exactly those three columns.

## RLS

`system_announcements` is **not** tenant-scoped (no `school_id`). It must
NOT receive an RLS policy. The PlatformDbContext connects as the BYPASSRLS
role, and SomaDbContext queries this table from the platform service's
context (not via tenant-scoped flows).

## Seeding

After migration, the existing `SystemSeeder` will:

- Add `platform.content.read` + `platform.content.write` to `super_admin`
  automatically (it always reconciles to the full permission registry).
- Add `platform.content.read` to `support_agent`, `billing_manager`, and
  `technical_admin` ONLY if those roles have zero permissions in the DB
  (first boot). Existing customised roles are left alone — see the comment
  in `SystemSeeder.SeedPlatformRolePermissionsAsync`.
- Apply both `content.read` + `content.write` to `content_manager` on
  first boot.

Existing environments already running with seeded role customisations:
either re-run with a clean DB, or manually insert the new permission rows
into `platform_role_permissions`.
