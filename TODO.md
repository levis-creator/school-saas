# Soma — Path to Production

Ordered checklist. Each phase unblocks the next; don't jump ahead. Status as of 2026-05-21 against the audit at the bottom.

Apps: `backend` (.NET API), `platform-admin` (admin SPA), `frontend` (tenant SPA), `marketing` (public site), `docs` (help).

---

## Phase 1 — Close out current branch work

Small finishes for what's already in-flight. Ship this before starting a new module.

- [x] **Commit the school feature override branch.** Backend (controller, service, entity, migration, integration tests), platform-admin frontend (full feature folder + page), and permission-guard primitives are all uncommitted. One PR.
- [x] **Surface 503 feature-disabled on tenant `frontend`.** The override flow has no user-visible effect today — when the backend returns 503 with a maintenance message, intercept in `useApi()` and render a friendly inline state. Otherwise the platform-admin override feature is a tree falling in an empty forest.
- [x] **Mirror permission-guard primitives into `apps/frontend/app/core/auth/`.** `useFeature`, `useAccess`, `<PermissionGuard>`, `v-can`, `<AccessButton>`. Mechanical port; needed by every tenant module that follows.
- [x] **Clean up the 55 pre-existing lint errors** across `platform-invoices/`, `platform-schools/`, `platform-subscriptions/` components and pages. Most are `vue/singleline-html-element-content-newline` and auto-fixable with `pnpm lint --fix`.

---

## Phase 2 — Tenant frontend MVP modules

Backend controllers exist for every module below; the gap is the tenant UI. Build read-paths first, write-paths second. Each is its own PR.

- [x] **Students module UI** ([Soma.Modules.Students/Controllers/StudentsController.cs](apps/backend/src/Soma.Modules.Students/Controllers/StudentsController.cs))
  - [x] List + search + filter by class (read-path PR; added `GET /students/classes` to power the filter)
  - [x] Detail page (profile + status + guardians).
  - [x] Create + edit (basic fields only; photo upload deferred). Exposed `Xmin` on `StudentResponseDto` so the client can drive optimistic-concurrency writes — also unblocks Transfer below.
  - [x] Transfer + status changes
  - [x] Photo upload. Verified storage wiring: `IStorageService`/`LocalStorageService` is registered, but `/files` is not served and the public-URL path is write-only — so photos are served through the authed API (`GET students/{id}/photo`) via the proxy instead, storing the storage key (not a URL) on the entity. Added `IStorageService.OpenReadAsync`.
  - [x] Guardians (full CRUD). New backend vertical (DTOs/validators/`IGuardianService`/`GuardiansController`): list/create+link/update/unlink/link-existing + tenant search, single-primary-contact enforcement, orphan soft-delete on unlink. Tenant guardians section on the detail page (add/edit/remove/set-primary + link a sibling's parent).
- [ ] **Attendance module UI** ([Soma.Modules.Attendance/](apps/backend/src/Soma.Modules.Attendance/))
  - Daily register per class (the screen teachers will live in)
  - Calendar/month view
  - Bulk mark present
- [ ] **Fees module UI** ([Soma.Modules.Fees/](apps/backend/src/Soma.Modules.Fees/))
  - Fee structures (school-wide)
  - Per-student assignments + balance
  - Initiate STK Push payment from a parent's invoice
  - Payment history per student
  - Reconciliation view (matched vs. unmatched M-Pesa callbacks)
- [ ] **Academics module UI** ([Soma.Modules.Academics/](apps/backend/src/Soma.Modules.Academics/))
  - Exam configuration (8-4-4 + CBC grading systems)
  - Marks entry grid (teacher's primary screen)
  - Positions/rankings
- [ ] **Report cards UI** — generation trigger + status + signed-URL download. Hangfire job orchestration is backend; frontend just kicks and polls.
- [ ] **Communications module UI** ([Soma.Modules.Communications/](apps/backend/src/Soma.Modules.Communications/))
  - SMS template library
  - Compose + send (single + bulk)
  - Delivery reports
- [ ] **Timetable module UI** ([Soma.Modules.Timetable/](apps/backend/src/Soma.Modules.Timetable/)) — builder, period slots, per-teacher export.

---

## Phase 3 — Onboarding & billing close the revenue loop

Without these, you can't take a single paying customer.

- [ ] **Public pricing page** on `marketing` ([apps/marketing/](apps/marketing/)) — fetches `GET /public/pricing` live. Currently `marketing/content/` has only default Nuxt UI Pro stub content.
- [ ] **Onboarding wizard** ([Soma.Modules.Identity/Controllers/OnboardingController.cs](apps/backend/src/Soma.Modules.Identity/Controllers/OnboardingController.cs)) — surfaced as `signup.soma.co.ke` or marketing CTA: school registration → owner setup → branding → initial config → first M-Pesa subscription payment.
- [ ] **Subscription billing on tenant `frontend`** — render current tier + status, show next renewal date, "Pay now" CTA for grace period. The `billing` feature folder exists; verify it's wired.
- [ ] **M-Pesa subscription renewal job** — verify the Hangfire recurring job runs, retries failed renewals, and transitions schools into the existing grace-period flow that drives the `upgrade-required` page.
- [ ] **End-to-end M-Pesa test in sandbox** — onboarding → first payment → renewal → grace → suspend. Document the test plan; this is what "ship to prod" means.

---

## Phase 4 — Production infrastructure

Required before pointing real DNS at the API.

- [ ] **Frontend CI** — only `backend-ci.yml` exists. Add lint + typecheck + test + build for `frontend`, `platform-admin`, `marketing`, `docs`.
- [ ] **Deployment workflow** — Docker image build + push, infra-of-choice deploy (we have Dockerfiles in each app dir).
- [ ] **Secrets management** — JWT signing keys, M-Pesa prod credentials, Africa's Talking, Resend, R2, Postgres URL, impersonation HMAC secret. Currently `platform-admin/nuxt.config.ts:35-44` has `impersonationTicketSecret: 'dev-impersonation-ticket-secret-change-me'` — verify this is overridden in every prod env.
- [ ] **Postgres backups** — automated, tested restore.
- [ ] **R2 prod bucket + signed URLs** — `IStorageService` already abstracted; provision the bucket, rotate keys per env.
- [ ] **Hangfire dashboard auth in prod** — verify `/hangfire` is super_admin-only (it's behind auth per prompt §13 but verify).
- [ ] **Observability** — Serilog destination (Better Stack / Loki / CloudWatch — pick one), basic dashboards, error alerting.
- [ ] **DNS + SSL** — `*.soma.co.ke` wildcard, `admin.soma.co.ke`, `api.soma.co.ke`, `help.soma.co.ke`. TLS via the chosen host.
- [ ] **Rate-limit tuning** — sensible per-tenant + per-IP defaults; load-test before launch.

---

## Phase 5 — Legal & compliance (KE)

Hard requirements under Kenya Data Protection Act 2019.

- [ ] **Privacy policy** page (marketing + linked from tenant signup).
- [ ] **Terms of service** page.
- [ ] **Cookie banner / consent** if any analytics fire.
- [ ] **DPO contact** published.
- [ ] **Data-export endpoint** ([Soma.Modules.Identity](apps/backend/src/Soma.Modules.Identity) or Platform) — KDPA right of access. Spec says `data_export` feature exists on Growth tier; verify it's actually implemented.
- [ ] **Data-deletion flow** — KDPA right to erasure. School-level + user-level.
- [ ] **Audit-log retention policy** documented and enforced via Hangfire prune job.

---

## Phase 6 — Post-launch polish

After paying customers; not blocking ship.

- [ ] **Analytics module UI** (Pro tier).
- [ ] **WhatsApp** integration (Pro tier).
- [ ] **Custom domains** UI ([apps/frontend/app/pages/settings/custom-domain.vue](apps/frontend/app/pages/settings/custom-domain.vue) exists — verify completeness).
- [ ] **ID cards** generation (Growth tier feature in §1).
- [ ] **Bulk SMS** scaling (Growth tier).
- [ ] **Custom roles** UI ([Soma.Modules.Identity](apps/backend/src/Soma.Modules.Identity) backend supports it; tenant UI to manage).
- [ ] **Help docs content** — populate `apps/docs/content/` beyond defaults. Block on customers actually needing this.

---

## Cross-cutting tech debt to track

- [ ] **Role data-scoping (not just permission gating).** Permission *checks* are enforced on both layers (every endpoint has a `Permission:`/`Feature:` policy via `PermissionHandler`; the frontend gates with `useAccess`). What's missing is narrowing the *data* by role: the `student` role ("sees only own record") and `parent` role ("sees only their children") currently get `students.read` and so receive the **full roster**. Closing this needs entity links that don't exist yet (User↔Student, parent↔children) — design it alongside the Students/Fees write-paths that would create those relationships, then add backend query filters (and matching UI). Until then, only assign `student`/`parent` roles in environments where the full-roster exposure is acceptable.
- [ ] Extract guard primitives + auth composables to a shared `packages/ui-auth` once the tenant `frontend` actually consumes them (don't do it speculatively — see [memory: KISS-over-DRY for one-consumer abstractions](.))
- [ ] Marketing site is on default Nuxt UI Pro template content. Replace.
- [ ] No `app.vue` in `frontend` checked here — actually there is one, but verify it includes `<UApp>` like `platform-admin` does (required for UTooltip/UModal portals).

---

## Audit snapshot (2026-05-20)

**Backend:** All 11 modules scaffolded with controllers (Identity has 10, others 1–2 each). Migrations exist. The most recent uncommitted work is school feature overrides in `Soma.Modules.Platform`.

**platform-admin:** Mature. 13 feature folders: auth, announcements, audit, feature-overrides, school-feature-overrides, impersonation, invoices, roles, schools, stats, subscriptions, tiers, users. New permission-guard primitives added in `core/auth/`.

**frontend (tenant):** Minimal. 4 feature folders: auth, announcements, billing, upgrade-required. Home page is a placeholder ([apps/frontend/app/pages/index.vue:38-41](apps/frontend/app/pages/index.vue#L38-L41) literally says "coming next"). This is the biggest gap.

**marketing, docs:** Default Nuxt UI Pro stub content.

**CI/CD:** Backend CI only.
