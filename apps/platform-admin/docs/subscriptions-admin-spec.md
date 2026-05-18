# Subscriptions, tiers, and cross-school billing — admin spec

**Status:** doc-only (Phase 5 of the platform-admin frontend plan). No code lands until the backend endpoints below exist.

**Audience:** the backend engineer adding the endpoints, then the frontend engineer building the surfaces.

## Why this exists

Today subscription tiers are seeded as DB rows (see [TierFeatures.cs](../../backend/src/Soma.Common/Features/TierFeatures.cs) and the seeder), and per-school subscription state lives in `school_subscriptions` ([SchoolSubscription.cs](../../backend/src/Soma.Modules.Identity/Entities/SchoolSubscription.cs)) + invoices in `billing_invoices` ([BillingInvoice.cs](../../backend/src/Soma.Modules.Billing/Entities/BillingInvoice.cs)). The platform team has **no UI to inspect or modify any of this** beyond seeing the tier slug on a school detail. Concretely:

- Price change requires a SQL migration.
- "Why was this school billed KES 5000 in March?" needs a DBA.
- A school in `PastDue` with three open invoices is invisible to support until a customer complains.
- Adding/disabling a tier is a code change + migration.

`billing_manager` is the role that needs this; `super_admin` also gets all of it; everyone else gets read-only or no access depending on the surface.

## Backend gaps (must land first)

The backend module path implied: a new `Soma.Modules.Platform.Billing` (or extend the existing `Soma.Modules.Billing` with a platform-tier controller). Either way, every endpoint here uses `PlatformScheme` and a `PlatformPermission:platform.billing.*` policy, **not** the existing school-scoped `[Route("billing")]` controller (which is for the school owner's own dashboard).

### New permissions

Add to `Soma.Common.Permissions.PlatformPermissions`:

```csharp
public const string BillingRead  = "platform.billing.read";   // subscriptions + invoices read
public const string BillingWrite = "platform.billing.write";  // tier edits, manual invoice ops
```

Assignments:
- `super_admin`: both.
- `billing_manager`: both.
- `support_agent`: `BillingRead` only (so they can answer "is this school past due?").
- `technical_admin`, `content_manager`: neither.

### Endpoint group A — Subscription tiers

#### `GET /platform/subscription-tiers`

Returns every tier (active + inactive). Permission: `BillingRead`.

Response: array of:
```json
{
  "id": "0192...",
  "slug": "starter",
  "name": "Starter",
  "monthlyPriceKes": 2500.00,
  "features": ["feature:students", "feature:fees", ...],
  "sortOrder": 1,
  "isActive": true,
  "schoolsCount": 47
}
```

`schoolsCount` is a left-join aggregate (count of `SchoolSubscription` rows pointing at this tier where status ∈ {Trial, Active, PastDue}). Indicates blast radius before edits.

Already-existing DTO `SubscriptionTierDto` ([SubscriptionTierDto.cs](../../backend/src/Soma.Modules.Identity/Dtos/Public/SubscriptionTierDto.cs)) is close — add `id` and `schoolsCount`. Keep the public DTO separate; this is a richer admin shape.

#### `PUT /platform/subscription-tiers/{id}`

Permission: `BillingWrite`. Updates name, monthlyPriceKes, features, sortOrder, isActive. `slug` is **immutable** (it's the foreign key for `school_subscriptions.TierSlug` historical references and the JWT claim source).

Request body (proposed):
```json
{
  "name": "Starter",
  "monthlyPriceKes": 2750.00,
  "features": ["feature:students", "feature:fees", ...],
  "sortOrder": 1,
  "isActive": true
}
```

Validation:
- `monthlyPriceKes`: ≥ 0, ≤ 100_000_000 KES.
- `features`: every entry must exist in `SomaFeatureRegistry.All`. Reject unknown feature codes.
- Cannot set `isActive = false` if `schoolsCount > 0` — force operator to migrate schools off first. (Or, alternative: allow but warn; flag this decision before implementation.)

**Critical behavior on price/feature change:**
- Price changes apply to **the next billing cycle**, not the current one. The renewal Hangfire job reads the live tier price at run time; existing open invoices keep their captured `AmountKes`.
- Feature changes apply **immediately** — JWT contains feature claims, so on next refresh schools see the new feature set. Document this loudly: an operator who removes `feature:fees` from Starter at 2pm cuts off paying customers at 2pm. Consider rate-limiting / requiring a second confirm for `isActive = false` and feature-removal edits.
- Every change is audit-logged with a diff payload (before/after).

#### `POST /platform/subscription-tiers`

Permission: `BillingWrite`. Creates a new tier. Same validation; `slug` must be unique.

Lower priority than `PUT` — adding new tiers is a quarterly-or-rarer event. Could be deferred without blocking the rest of Phase 5.

### Endpoint group B — Subscriptions

#### `GET /platform/subscriptions`

Permission: `BillingRead`. Paginated, filterable.

Query parameters:
- `page` (default 1)
- `pageSize` (default 25, max 200)
- `status` (filter: `Trial | Active | PastDue | Cancelled | Suspended`)
- `tierSlug` (filter)
- `search` (matches school name OR subdomain)

Response (paginated wrapper matches the existing `PaginatedResponse<T>` shape):
```json
{
  "items": [
    {
      "subscriptionId": "0192...",
      "schoolId": "0192...",
      "schoolName": "Kilimani Academy",
      "subdomain": "kilimani",
      "tierSlug": "starter",
      "tierName": "Starter",
      "monthlyPriceKes": 2500.00,
      "status": "PastDue",
      "startedAt": "2026-01-15T08:00:00Z",
      "currentPeriodEndsAt": "2026-05-15T00:00:00Z",
      "cancelledAt": null,
      "openInvoicesCount": 2
    }
  ],
  "page": 1,
  "pageSize": 25,
  "total": 217
}
```

`openInvoicesCount` is the count of invoices in `Open` or `Overdue` status — surfaces the "needs attention" signal in the list view.

#### `GET /platform/schools/{id}/subscription`

Permission: `BillingRead`. Detail for one school. Returns the same item shape as the list, plus the most recent 12 invoices inline. Used by the Subscription tab on the school detail page.

#### `POST /platform/subscriptions/{id}/change-tier`

Permission: `BillingWrite`. Admin-initiated tier change. Request: `{ "tierSlug": "growth", "reason": "Customer upgrade — Q2 sales deal" }`.

Behavior:
- Mirrors the existing school-scoped `POST /billing/subscription/change-tier` ([BillingController.cs](../../backend/src/Soma.Modules.Billing/Controllers/BillingController.cs)) but bypasses the "current user must be school owner" check — platform operators can change tiers on behalf of customers.
- Effective at the start of the next billing period (don't prorate at MVP; document explicitly).
- `reason` is required and goes to the audit log.

#### `POST /platform/subscriptions/{id}/cancel`

Permission: `BillingWrite`. Request: `{ "reason": "Customer-requested cancellation — ticket #4821" }`. Sets `Status = Cancelled`, `CancelledAt = now`. The school's existing JWT-encoded features persist until the period ends; on renewal the school flips to suspended state.

#### `POST /platform/subscriptions/{id}/reactivate`

Permission: `BillingWrite`. Reverses a `Cancelled` subscription (only if `CancelledAt` is within the current period — past that point treat it as a fresh subscription with a new `change-tier` flow).

### Endpoint group C — Invoices

#### `GET /platform/invoices`

Permission: `BillingRead`. Paginated, filterable.

Query params:
- `page`, `pageSize`
- `status` (`Open | Paid | Overdue | Cancelled`)
- `schoolId` (filter to one school)
- `from`, `to` (date range over `BillingPeriodStart`)

Response items mirror `BillingInvoice` fields plus the parent school's name + subdomain (joined):
```json
{
  "id": "0192...",
  "schoolId": "0192...",
  "schoolName": "Kilimani Academy",
  "subdomain": "kilimani",
  "subscriptionId": "0192...",
  "tierSlug": "starter",
  "amountKes": 2500.00,
  "billingPeriodStart": "2026-04-01",
  "billingPeriodEnd": "2026-04-30",
  "dueDate": "2026-05-05",
  "status": "Overdue",
  "paidAt": null,
  "mpesaReceiptNumber": null
}
```

#### `POST /platform/invoices/{id}/mark-paid`

Permission: `BillingWrite`. For when a school pays via bank transfer / cash and the M-Pesa callback never fires. Request: `{ "mpesaReceiptNumber": null, "note": "Bank transfer 2026-05-04, ref EQ-883291" }`.

Sets `PaidAt = now`, leaves `MpesaReceiptNumber` null. Audit-logged with `note`.

#### `POST /platform/invoices/{id}/void`

Permission: `BillingWrite`. Cancels an open invoice (`Status = Cancelled`). Required for refunds, billing errors, or comp'd months. Request: `{ "reason": "..." }` mandatory.

## Frontend shape (when endpoints land)

### New feature: `platform-billing`

`apps/platform-admin/app/features/platform-billing/` with the usual structure:

- `domain/types.ts` — `SubscriptionTier`, `PlatformSubscription`, `Invoice`, status enums.
- `application/ports.ts` — split into `TiersGateway`, `SubscriptionsGateway`, `InvoicesGateway` (separate concerns; one file with three interfaces is fine).
- `application/` use cases:
  - `listTiersUseCase`, `updateTierUseCase`, `createTierUseCase`
  - `listSubscriptionsUseCase`, `getSchoolSubscriptionUseCase`, `changeTierUseCase`, `cancelSubscriptionUseCase`, `reactivateSubscriptionUseCase`
  - `listInvoicesUseCase`, `markInvoicePaidUseCase`, `voidInvoiceUseCase`
- `infrastructure/httpBillingGateway.ts` — single gateway implementing all three port interfaces.
- `composables/` — `useSubscriptionTiers`, `usePlatformSubscriptions`, `useSchoolSubscription(id)`, `usePlatformInvoices`.
- `components/` — see page sections below.

### New page: `pages/tiers/index.vue`

Permission gate: `platform.billing.read`. Write actions gated separately on `platform.billing.write`.

Layout:
- Single table: Name · Slug · Price · Active · Schools count · Sort order · Actions.
- "Edit" opens a dialog with all editable fields.
- A prominent **"Changing prices applies to next billing cycle; changing features applies immediately"** banner on the page.
- The edit dialog has a **confirmation step** when the change involves: (a) feature removal, (b) `isActive = false`, (c) price change > 50%. Banner copy explains blast radius (schools affected).

Components: `TiersTable.vue`, `EditTierDialog.vue`, `TierFeaturePicker.vue` (checkbox grid sourced from a backend `/platform/features` endpoint or a frontend constant kept in sync with `SomaFeatureRegistry`; prefer the endpoint to avoid drift).

### New page: `pages/subscriptions/index.vue`

Permission gate: `platform.billing.read`.

Layout:
- Filter bar: status select, tier select, search input.
- Table: School · Subdomain · Tier · Status · Period ends · Open invoices · Actions.
- Status badges colored: Trial=warning, Active=success, PastDue=error, Cancelled=neutral, Suspended=error.
- Row action: "View" → links to the school detail page's Subscription tab.

Components: `SubscriptionsTable.vue`, `SubscriptionsFiltersBar.vue`, `SubscriptionStatusBadge.vue`.

### New page: `pages/invoices/index.vue`

Permission gate: `platform.billing.read`.

Layout:
- Filter bar: status, date range, school select.
- Table: School · Tier · Period · Amount · Due · Status · M-Pesa receipt · Actions.
- Quick filters at the top: "Open", "Overdue", "Paid this month".
- Bulk-select rows + "Mark paid" / "Void" bulk actions — but require a reason for each (modal with one reason field shared across the selected rows).

Components: `InvoicesTable.vue`, `InvoiceFiltersBar.vue`, `MarkInvoicePaidDialog.vue`, `VoidInvoiceDialog.vue`.

### Extension to `pages/schools/[id].vue`

The Subscription tab placeholder in [pages/schools/[id].vue](../app/pages/schools/[id].vue) becomes the real thing:

- Section 1: Subscription overview card (tier, status, period end, "Change tier" + "Cancel" buttons — gated on `platform.billing.write`).
- Section 2: Recent invoices table (last 12, no pagination).
- Section 3: "Audit trail (billing only)" — filtered slice of `/platform/audit-log` showing actions with `entityType IN (subscription, invoice, tier)` for this school.

New components: `SchoolSubscriptionCard.vue`, `SchoolInvoicesTable.vue`, `ChangeTierDialog.vue` (tier picker + reason field), `CancelSubscriptionDialog.vue` (reason field; confirms with school name).

### Sidebar / nav

Add a "Billing" section to [layouts/default.vue](../app/layouts/default.vue) with three children under it:
- Subscriptions (`/subscriptions`)
- Invoices (`/invoices`)
- Tiers (`/tiers`)

Gate the whole section on `useCan('platform.billing.read')`.

## Risks / things to double-check before building

1. **Feature change is immediate by design.** Document this in the UI prominently. Consider adding a "schedule this change for tomorrow at midnight EAT" option later — not MVP.
2. **Decimal vs float on prices.** Backend uses `decimal` (good). Frontend must use string-formatted display (e.g. `Intl.NumberFormat('en-KE', { style: 'currency', currency: 'KES' })`) and parse via `parseFloat` defensively. Don't introduce JS Number drift on round-trip.
3. **Pagination on invoices.** With 200 schools × 12 months of history = 2,400 rows after one year. Default `pageSize` of 25 + filters is fine, but the table must not load all rows server-side just to compute "total open".
4. **Idempotency on mark-paid.** If the M-Pesa callback fires after an operator manually marks-paid, the existing M-Pesa idempotency (CheckoutRequestID unique constraint) should win — the manual mark adds `mpesaReceiptNumber = null` and the callback would create a duplicate row. Decision: prefer "first writer wins" + audit-log both attempts. Need backend test coverage on this race.
5. **Permission inheritance with `super_admin`.** `useCan` already short-circuits on super_admin — keep that for billing too. No special case.
6. **Tier deletion.** Not in scope here. If we ever need it, soft-delete (`isActive = false`) is the lever; never hard-delete a tier that has historical `SchoolSubscription` rows pointing at it.
7. **Invoice tier price drift.** `BillingInvoice.AmountKes` is captured at invoice generation time. If an operator changes the tier price mid-month, in-flight Open invoices keep their old price. The Subscription tab should make this clear — show the captured amount on the invoice, the current tier price on the subscription card.

## What's explicitly out of scope here

- Per-school custom pricing (overrides beyond tier). Defer until we have a customer who needs it.
- Pro-rata refunds on cancellation.
- Annual / multi-month subscription terms.
- Multi-currency.
- Coupons / promo codes.
- Stripe / card payment integration (M-Pesa only at MVP).
- Email/SMS dunning automation for overdue invoices (separate Hangfire-job effort — flag during implementation).

## Estimated work when endpoints exist

- Backend: 4–6 days (three endpoint groups + service layer + audit + tests + migrations for any DTO-shape adjustments + email/Hangfire integration for past-due notifications).
- Frontend: 3–4 days (three pages + school detail extension + ~12 components + composables + tests). Reuses Phase 1's table/dialog/filter patterns.

## Sequencing recommendation if backend lands incrementally

1. Tiers read + edit first (smallest scope, most-asked-for by ops).
2. Subscriptions list + school detail tab (read-only).
3. Tier-change + cancel + reactivate.
4. Invoices list + mark-paid + void.
5. Audit-log slice on school detail.

Ship each as a separate PR; each is independently valuable.
