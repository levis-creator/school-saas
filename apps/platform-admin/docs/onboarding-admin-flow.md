# Admin-initiated school onboarding — design spec

**Status:** doc-only (Phase 4 of the platform-admin frontend plan). No code lands until the backend endpoints below exist.

**Audience:** the backend engineer who adds the endpoints, then the frontend engineer who builds the wizard against them.

## Why this exists

Today there's exactly one path to create a school: `POST /public/schools/register` (see [OnboardingController.cs](../../backend/src/Soma.Modules.Identity/Controllers/OnboardingController.cs)) — fully self-serve, called from the public marketing site. Platform operators (`support_agent`, `super_admin`) have **no way to create a school on someone's behalf**. Real-world cases this is for:

- A school owner who can't navigate the self-serve flow (phone-only customer, low digital literacy).
- A sales-led deal where pricing was negotiated and we promised "we'll set it up for you".
- Demo schools needed for support / training, with no real owner attached.

Forcing operators to use the public flow has two problems: (1) it's clunky over the phone — operator has to relay every field, and (2) verification goes to the customer's email, blocking the operator from completing setup in one sitting.

## Backend gaps (must land first)

### Endpoint: `POST /platform/schools`

Creates a school + invites the owner in one call. Owner gets a one-time invite link (not a password); first sign-in walks them through password setup.

**Auth:** `PlatformScheme`, permission `platform.schools.write` (gates by reusing the existing schools-write permission rather than minting a new code — `support_agent` already has it).

**Request body** (proposed):
```json
{
  "subdomain": "kilimani",
  "schoolName": "Kilimani Academy",
  "tierSlug": "starter",
  "ownerEmail": "founder@kilimani.ac.ke",
  "ownerFirstName": "Aisha",
  "ownerLastName": "Wanjiku",
  "brandPrimaryColor": "#1e40af",
  "notes": "Sales handoff — Q2 2026 deal, demo discount applied via tier"
}
```

Validation:
- `subdomain`: matches the existing `^[a-z0-9-]+$` regex; not in reserved list (`admin`, `api`, `www`, `help`, `app`, `status`); not already taken (reuse `IOnboardingService.CheckSubdomainAsync`).
- `tierSlug`: must reference an active `SubscriptionTier`.
- `ownerEmail`: not already used as a `User` email for the SAME school (cross-school email reuse is fine — see existing identity model).
- `brandPrimaryColor`: optional, hex `#RRGGBB`; defaults to platform default.

**Response body** (proposed):
```json
{
  "schoolId": "0192d3c6-...",
  "subdomain": "kilimani",
  "ownerEmail": "founder@kilimani.ac.ke",
  "dashboardUrl": "https://kilimani.soma.co.ke",
  "inviteUrl": "https://kilimani.soma.co.ke/accept-invite?token=..."
}
```

Mirrors `RegisterSchoolResponseDto` ([RegisterSchoolResponseDto.cs](../../backend/src/Soma.Modules.Identity/Dtos/Public/RegisterSchoolResponseDto.cs)) but with `inviteUrl` instead of `verifyUrl` — semantically different: this is "we created the account, here's where the owner finishes setup", not "click to confirm your email".

**Side effects:**
1. Create `School` row with `Status = PendingVerification` (until owner signs in for the first time).
2. Create `SubscriptionTier` link via a `SchoolSubscription` row, `Status = Trial`, `StartedAt = now`, `CurrentPeriodEndsAt = now + 30 days`. Match the existing seeder behavior.
3. Create the owner `User` (no password set), `Status = PendingVerification`.
4. Create the `school_owner` `SchoolMembership` linking them.
5. Issue a one-time `invite_token` (UUIDv7, 7-day TTL, stored hashed).
6. Send the invite email (Resend) using a new `OperatorCreatedSchoolInviteTemplate` — different copy than the self-serve verify email ("Your platform admin has set up Soma for you" vs. "Confirm your email").
7. Audit-log via `IAuditService` with `subject = platform user id`, `target = school id`, `action = "platform.schools.create"`, payload includes operator's notes.

**Edge cases:**
- 409 if subdomain taken.
- 409 if owner email already has an active membership in this same school (would only happen on retry; idempotency would be nicer but explicit error is fine at MVP).
- 422 if `tierSlug` references an inactive tier (don't let operators sell deprecated tiers).

### Endpoint: `POST /platform/schools/check-subdomain`

Optional but useful: lets the wizard validate subdomain availability *before* the operator fills the rest of the form. We already have `GET /public/schools/availability` — adding a platform-tier alias means we don't have to rely on the public route from authenticated code and audit logs stay coherent.

**Request:** `{ "subdomain": "kilimani" }`

**Response:** `{ "subdomain": "kilimani", "available": true }`

Bonus: include a `"reservedReason"` field (`"taken" | "reserved" | "invalid_format" | null`) so the wizard can show a specific error rather than just "unavailable".

### Endpoint: `POST /platform/schools/{id}/resend-invite`

Reissues the owner invite if the original link expired or the operator typed the wrong email. Rotates the previous token (invalidates it). Same auth + audit as the create call. Returns the new `inviteUrl`.

## Frontend shape (when endpoints land)

### New feature directory

Extend the existing `platform-schools` feature rather than creating a parallel one — these calls are "schools the platform manages", same conceptual surface:

- `application/createSchoolUseCase.ts` — validates client-side, calls gateway, returns the response (operator wants the invite URL visible to copy/paste).
- `application/resendInviteUseCase.ts`.
- `application/checkSubdomainUseCase.ts`.
- `infrastructure/httpSchoolsGateway.ts` extends with `create()`, `checkSubdomain()`, `resendInvite()`.
- `composables/useCreateSchool.ts` — exposes `createSchool(input)` + `checkSubdomain(subdomain)` (debounced) + reactive availability state.

### New page: `pages/schools/new.vue`

Multi-step wizard using `UStepper` (Nuxt UI 4). Four steps; each gate-validates before allowing Next.

1. **Identity** — `subdomain` (with debounced availability check + green/red indicator), `schoolName`. Subdomain is sticky once chosen; changing it later requires a separate "rename" endpoint that doesn't exist yet.
2. **Branding** — `brandPrimaryColor` picker. Optional — Skip button explicit. Preview swatch.
3. **Tier** — Radio list of active `SubscriptionTier` rows (fetched from `/public/pricing` since the data is identical and the public endpoint is already cached). Show price + feature bullets. Default selection: `starter`.
4. **Owner invite** — `ownerEmail`, `ownerFirstName`, `ownerLastName`, optional `notes` (free-text textarea, "Internal note — visible in audit log").

After submit, land on a **success state** that:
- Shows the green checkmark + school name.
- Displays the invite URL in a copy-to-clipboard field ("Send this to the owner if the email doesn't arrive").
- Has two CTAs: "View school" → `/schools/{id}`, "Create another" → resets wizard to step 1.

### Navigation entry

Add a `+ New school` button in [pages/schools/index.vue](../app/pages/schools/index.vue)'s `AppPageHeader#actions` slot. Gate it on `useCan('platform.schools.write')`.

### Permission model

- `super_admin`: unconditional.
- `support_agent`: yes — they're the operators who'll use this most.
- `billing_manager`: yes — they sometimes create demo schools for sales calls.
- `technical_admin`: no — they don't deal with customer setup.
- `content_manager`: no.

(Backend gates via `platform.schools.write`; assign it to the relevant role rows in the seeder if it isn't already on `support_agent`/`billing_manager` — verify before implementation.)

## Risks / things to double-check before building

1. **Invite token TTL.** 7 days matches password-reset conventions but means a school created on Monday could be unverified by next Monday. Decide if expired invites should auto-suspend the school or stay in `PendingVerification` forever pending manual retry.
2. **Tier downgrade on conversion.** If the operator picks Pro for a sales demo and the customer later signs the contract for Starter, we need a clean tier-change path. That lives in Phase 5 (subscription admin), not here, but the create endpoint shouldn't lock anything.
3. **Owner email = operator's own email.** Disallow at the validator level — an operator setting themselves up as a school owner is the start of a privilege-escalation pattern we don't want to enable casually.
4. **Audit-log payload size.** `notes` is unbounded text; cap at ~2 KB or refuse + 422.
5. **Concurrent create with the same subdomain.** EF will fail on the unique index; map to 409 cleanly in the exception handler middleware.
6. **First-sign-in flow.** The invite-accept page lives on the **school subdomain** (`apps/frontend`), not platform-admin. That page does NOT exist yet — same situation as Phase 2's impersonation accept route. When `apps/frontend` gets an auth layer, the invite-accept page slots in alongside.

## What's explicitly out of scope here

- Bulk school creation (CSV upload).
- Re-parenting an existing school's owner to a different user.
- Editing a school's subdomain after creation.
- Auto-generated branding (logo upload) — Phase 1's logo-upload endpoint is already wired to the school dashboard, not the platform admin path.

## Estimated work when endpoints exist

- Backend: 1–2 days (endpoint + invite template + email job + audit + tests).
- Frontend: ~1 day (wizard + composable + tests). Reuses existing primitives (`AppPageHeader`, `AppErrorState`, `useCan`, dialog/form patterns from `CreatePlatformUserDialog`).
