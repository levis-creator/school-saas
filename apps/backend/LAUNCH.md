# Soma — production launch checklist

This is the cut-over runbook for promoting Soma from staging to production.
It is meant to be worked top-to-bottom in order; do not skip ahead.

## 1. Infrastructure prerequisites

- [ ] Production Postgres 15+ provisioned (managed, with PITR enabled, at
      least 7-day retention).
- [ ] Three database roles created — `soma_admin` (migrations only,
      superuser-equivalent within the DB), `soma_platform` (`BYPASSRLS`),
      `soma_app` (RLS subject — *no* `BYPASSRLS`).
- [ ] Production Redis provisioned (persistence enabled, AUTH on, TLS on).
- [ ] Object storage bucket (R2 or S3) provisioned, per-school prefix
      convention enforced via IAM policy.
- [ ] Wildcard TLS certificate for `*.soma.co.ke` and `soma.co.ke` issued
      and mounted on the load balancer / ingress.
- [ ] DNS A/AAAA records: `*.soma.co.ke` → load balancer.
- [ ] Reserved subdomains (`admin`, `api`, `www`, `help`, `app`, `status`)
      configured in `appsettings.Production.json:Tenancy.ReservedSubdomains`.

## 2. Secrets

Every secret below is stored in the production secret manager (1Password
Vault / AWS Secrets Manager) — never in env files or git.

- [ ] `ConnectionStrings:Soma` (uses `soma_app` role)
- [ ] `ConnectionStrings:SomaPlatform` (uses `soma_platform` role)
- [ ] `ConnectionStrings:SomaMigrations` (uses `soma_admin` role; only
      loaded by the migration job, not by the running API)
- [ ] `Redis:ConnectionString`
- [ ] `Jwt:School:Key` (≥ 32 bytes, generated fresh — never reuse
      staging keys)
- [ ] `Jwt:Platform:Key` (separate from School; same length rules)
- [ ] `Storage:R2:AccessKeyId`, `Storage:R2:SecretAccessKey`,
      `Storage:R2:Bucket`, `Storage:R2:Endpoint`
- [ ] `Mpesa:ConsumerKey`, `Mpesa:ConsumerSecret`, `Mpesa:PassKey`,
      `Mpesa:BusinessShortCode` — per-school values are stored in DB
      under `IDataProtector` encryption; only the
      platform-level Daraja credentials live in secrets.
- [ ] `AfricasTalking:ApiKey`, `AfricasTalking:Username`
- [ ] `Email:Resend:ApiKey`
- [ ] Seq (or Better Stack) write key

## 3. Database migration

The API never runs migrations on boot — that's a separate job, by design,
so a botched deploy doesn't corrupt the schema and so we can roll back the
API without the DB diverging.

- [ ] Take a fresh PITR snapshot (`pg_dump` to S3 if no managed snapshot).
- [ ] Run migration job: `dotnet ef database update --connection
      "$ConnectionStrings__SomaMigrations"`.
- [ ] Apply any out-of-band SQL (RLS policies are part of the migrations —
      no separate step needed).
- [ ] Run the seeder once, in idempotent mode, to ensure system roles +
      tier rows + the platform super-admin exist. Required env vars
      (sourced from the secrets manager, never committed):
      - `SOMA_SEED=true`
      - `Seed__PlatformSuperAdminEmail` (real address, not `admin@soma.local`)
      - `Seed__PlatformSuperAdminPassword` (≥ 12 chars, not a committed
        placeholder — the seeder refuses to run otherwise)
      - `Seed__SeedDevTenant=false` (defaults false; never `true` in prod)

      Command: `DOTNET_ENVIRONMENT=Production SOMA_SEED=true dotnet Soma.Api.dll`
      The seeder is idempotent and skips the super-admin if the email
      already exists — to rotate the admin password, delete the row first.

## 4. Deploy

- [ ] Build container image; tag with the git SHA *and* a semver release tag.
- [ ] Roll out blue-green or to one canary node first.
- [ ] Smoke-check `/health/live` returns 200 on the new image before
      shifting any traffic.
- [ ] Smoke-check `/health/ready` returns Healthy (Postgres + Redis
      probes both green).

## 5. Smoke tests (production)

Run against the production URL once traffic is shifted:

- [ ] `curl https://kilimani.soma.co.ke/health/live` → 200
- [ ] `curl https://admin.soma.co.ke/health/live` → 200 (no tenant
      resolution required for reserved subdomain)
- [ ] `curl https://unknown.soma.co.ke/health/live` → 404
      `school_not_found`
- [ ] Owner login on a real school subdomain → JWT issued; `/me` returns
      `role_slug: school_owner` and the expected `permissions[]` /
      `features[]`.
- [ ] Platform admin login on `admin.soma.co.ke` → platform JWT issued;
      the same JWT rejected (401) on a school subdomain.
- [ ] Hangfire dashboard `https://admin.soma.co.ke/hangfire` loads only
      for the platform JWT; everyone else gets 401/403.
- [ ] Response headers on any endpoint contain `Strict-Transport-Security`,
      `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`,
      `Referrer-Policy: no-referrer`.

## 6. Load test gate

The §17 SLO must hold on the production stack before we open signups.

```bash
k6 run -e BASE_URL=https://kilimani.soma.co.ke \
       -e OWNER_EMAIL=$OWNER_EMAIL \
       -e OWNER_PASSWORD=$OWNER_PASSWORD \
       tests/load/login_and_list.js
```

- [ ] p95 login < 600 ms
- [ ] p95 list students < 400 ms
- [ ] error rate < 1 %

If any threshold fails: do *not* announce launch. File an incident,
profile the hot path, fix, redeploy, re-run.

## 7. Pen test gate

- [ ] All integration security tests pass (`dotnet test --filter
      SecurityTests`). Snapshot the green result into the launch ticket.
- [ ] Third-party scan (ZAP baseline / Burp Pro) against staging — no
      High findings open. Mediums triaged and either accepted or
      ticketed.
- [ ] Confirm no `IgnoreQueryFilters()` calls exist outside of
      `PlatformDbContext`, audit-log reads, and the explicit cross-school
      Hangfire jobs. Grep the codebase:
      `grep -r "IgnoreQueryFilters" src/ | wc -l` should match the
      whitelist count from §19.

## 8. Observability

- [ ] Serilog → Seq (or Better Stack) pipeline emitting on production —
      verify a representative request has `school_id`, `user_id`,
      `correlation_id` fields populated.
- [ ] Alerting wired: 5xx rate > 1% in 5 min → PagerDuty; readiness
      check unhealthy for > 60s → PagerDuty.
- [ ] On-call runbook stored alongside this file (see §6 of prompt.md).

## 9. Roll-back plan

If anything in §5 fails:

1. Shift traffic back to the previous green deployment.
2. *Do not* roll back the database unless absolutely necessary — the
   migration is forward-compatible; the previous API can read the new
   schema. Only roll the DB if the migration itself broke production.
3. Open an incident, post in `#soma-oncall`, capture timeline.

## 10. Announce

Only after every checkbox above is ticked:

- [ ] Update status page.
- [ ] Notify pilot schools.
- [ ] Open public signups via the marketing site banner.
