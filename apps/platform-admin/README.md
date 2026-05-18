# Soma Platform Admin

The super-admin console for the Soma School SaaS — runs at `admin.soma.co.ke` and is the only surface the platform team uses to manage schools, operators, and platform-wide configuration. **Not** a school dashboard.

## Stack

- Nuxt 3 + Nuxt UI 4 + Tailwind 4
- Vitest + `@nuxt/test-utils` for testing
- ESLint (`@nuxt/eslint`) for lint
- pnpm

## Quick start

```bash
pnpm install
cp .env.example .env       # then fill in real values
pnpm dev                   # http://admin.lvh.me:3001 (configure your port)
```

Local development assumes:
- Backend running on `http://localhost:5000`
- `lvh.me` for subdomain wildcards (resolves all subdomains to 127.0.0.1)
- A seeded platform operator account (see backend seeder)

## Scripts

| Command | Does |
|---|---|
| `pnpm dev` | Nuxt dev server |
| `pnpm build` | Production build |
| `pnpm preview` | Serve the production build |
| `pnpm test` | Vitest unit + composition tests |
| `pnpm test:watch` | Watch mode |
| `pnpm lint` | ESLint |
| `pnpm typecheck` | `nuxt typecheck` — strict, fails CI |

## Architecture

The codebase follows a **per-feature clean architecture** pattern. Each feature owns its full vertical slice; cross-feature imports go through `~/core/*` or `~/features/{name}/domain` types only.

```
app/
├── core/                      # cross-cutting primitives
│   ├── auth/                  # useCan, useHasRole
│   ├── http/                  # useApi, ApiClient type
│   └── ui/                    # AppPageHeader, AppEmptyState, AppLoading, AppErrorState,
│                              # useSearchGroups (command palette)
├── features/
│   ├── auth/                  # platform login + session + /me reconciliation
│   ├── platform-schools/      # schools list/detail/create-wizard/suspend/reactivate
│   ├── platform-subscriptions/# subscription list + per-school detail bundle + lifecycle actions
│   ├── platform-invoices/     # invoice list/mark-paid/void
│   ├── platform-tiers/        # tier catalog CRUD + schools-count
│   ├── platform-users/        # operator CRUD + per-user permission overrides
│   ├── platform-roles/        # platform role CRUD + role permission editor
│   ├── platform-audit/        # audit log list/detail/export
│   ├── platform-stats/        # dashboard stats
│   └── platform-impersonation/# admin → school subdomain handoff
├── components/                # app-shell components (UserMenu only today)
├── layouts/                   # default (authed) + auth (login)
├── middleware/                # auth.global.ts (auth + permission gate)
├── pages/                     # routes
├── plugins/                   # session.client.ts (refreshes /me on mount + focus)
└── docs/                      # design specs for backend-blocked phases (4 + 5)
server/
├── api/auth/                  # /api/auth/login, /api/auth/logout — sets refresh cookie
├── api/impersonate/           # /api/impersonate/handoff, /api/impersonate/redeem
└── features/                  # server-side helpers (cookies, ticket signing, jti store)
```

### Per-feature shape

```
features/<name>/
├── domain/
│   ├── types.ts               # plain TypeScript types (no Vue, no transport)
│   └── errors.ts              # domain errors thrown by use cases
├── application/
│   ├── ports.ts               # gateway interface(s) — outbound dependencies
│   ├── <verb><Entity>UseCase.ts  # one use case per file, factory pattern
│   └── __tests__/             # unit tests for use cases (node env)
├── infrastructure/
│   └── http<Name>Gateway.ts   # ApiClient-based implementation of the port
├── composables/
│   └── use<Name>.ts           # composition root: builds gateway + use cases,
│                              #   wraps useAsyncData / imperative actions
└── components/
    └── <Pascal>.vue           # auto-imported (no path prefix needed in templates)
```

**Layering rules:**
- `domain` depends on nothing.
- `application` depends only on its own `domain` (port types) and other features' `domain`.
- `infrastructure` depends on `application` (the port) + `~/core/http`.
- `composables` depend on `application` + `infrastructure`. The composable is the **composition root**.
- `components` depend on `composables` only — they never import gateways or use-case factories directly.

**Architectural invariants** (any PR violating these gets rejected):
1. All API calls go through `useApi()` so 401s redirect uniformly.
2. `useCan(perm)` must mirror backend `PlatformPermissionHandler`: `super_admin` short-circuits to true.
3. The cookie session is `httpOnly` for the refresh token; the access token lives in a separate non-httpOnly cookie ([cookieSessionStore.ts](app/features/auth/infrastructure/cookieSessionStore.ts)). Don't bypass either.
4. Tests: domain/application in node env; composables use `// @vitest-environment nuxt`. Ports mocked with `vi.fn().mockResolvedValue`.

## Adding a feature — walkthrough

Add a new feature called `platform-X` (mirrors the existing pattern):

1. **Domain shape**
   ```
   app/features/platform-X/domain/types.ts
   app/features/platform-X/domain/errors.ts  # optional
   ```
   Mirror the backend DTO exactly. No client-side renames. Keep enums numeric if backend serializes that way (see `SchoolStatus`).

2. **Port + use cases**
   ```
   app/features/platform-X/application/ports.ts
   app/features/platform-X/application/list<X>UseCase.ts
   app/features/platform-X/application/__tests__/list<X>UseCase.test.ts
   ```
   Each use case is a factory: `function createList<X>UseCase(gateway: XGateway): List<X>UseCase`. Pure — no Vue, no Nuxt imports. Test directly by passing a `vi.fn()` mock gateway.

3. **Infrastructure (gateway)**
   ```
   app/features/platform-X/infrastructure/http<X>Gateway.ts
   ```
   Takes an `ApiClient` (from `~/core/http/types`), returns the port. One method per port method. No domain knowledge — it's pure transport.

4. **Composable**
   ```
   app/features/platform-X/composables/usePlatform<X>.ts
   ```
   Composition root:
   ```ts
   export function usePlatformX(params?: Ref<...>) {
     const api = useApi()
     const gateway = createHttpXGateway(api)
     const list = createListXUseCase(gateway)
     const query = useAsyncData('platform-x', () => list(...), { server: false, watch: [params] })
     return { ...query, /* imperative actions */ }
   }
   ```

5. **Components**
   ```
   app/features/platform-X/components/XTable.vue
   app/features/platform-X/components/X<Verb>Dialog.vue
   ```
   Auto-imported — no `import` needed in templates. Use `useToast()` for user feedback, `useCan('platform.X.write')` for action gating.

6. **Pages**
   ```
   app/pages/X/index.vue
   ```
   ```vue
   <script setup lang="ts">
   definePageMeta({ permission: 'platform.X.read' })
   useSeoMeta({ title: 'X — Soma Platform Admin' })
   // ...
   </script>
   ```
   `definePageMeta({ permission })` is read by the global middleware ([auth.global.ts](app/middleware/auth.global.ts)) — pages with a permission the user doesn't hold are bounced to `/forbidden`.

7. **Sidebar entry**
   Edit [app/layouts/default.vue](app/layouts/default.vue) and add the link to the `links` array.

8. **Command palette entry (optional)**
   Extend [app/core/ui/useSearchGroups.ts](app/core/ui/useSearchGroups.ts) to add a new group fetched from the new feature.

9. **Tests**
   - 1 unit test per use case (node env).
   - 1 component smoke test for non-trivial components.
   - For composables that integrate with Nuxt context, use `// @vitest-environment nuxt` and mock `useAuth`/`useApi` via `mockNuxtImport` (see [`useCan.test.ts`](app/core/auth/__tests__/useCan.test.ts) for the pattern).

## Existing pages and the permission each requires

| Route | Permission | Notes |
|---|---|---|
| `/` | (authed) | Dashboard with stats + recent schools |
| `/login` | (public) | `definePageMeta({ auth: false })` |
| `/forbidden`, `/not-found`, `/upgrade-required` | (authed) | Soft-error surfaces |
| `/profile` | (authed) | Read-only operator profile |
| `/schools` | `platform.schools.read` | List + filters + "New school" button (write-gated) |
| `/schools/new` | `platform.schools.write` | 4-step admin-initiated onboarding wizard |
| `/schools/[id]` | `platform.schools.read` | Detail + suspend/reactivate (write-gated) + Subscription tab (tier, recent invoices, change tier, cancel) + impersonate (gated `platform.impersonate`) |
| `/subscriptions` | `platform.subscriptions.read` | All school subscriptions + change-tier/suspend/cancel (write-gated) |
| `/invoices` | `platform.invoices.read` | All invoices across tenants + mark-paid/void (write-gated) |
| `/tiers` | `platform.tiers.read` | Tier catalog CRUD; deactivate-with-attached-schools surfaces a warning |
| `/users` | `platform.users.read` | Operator CRUD |
| `/roles` | `platform.roles.read` | Role permission matrix |
| `/audit` | `platform.audit.read` | Cross-tenant audit log |
| `/settings` | (authed) | Hangfire link + future feature flags; super_admin sees more |

## Backend dependencies

- `apiBase` (env: `NUXT_PUBLIC_API_BASE`) — Soma backend base URL.
- `impersonationTicketSecret` (env: `NUXT_IMPERSONATION_TICKET_SECRET`) — HMAC key for impersonation handoff tickets. **Override in production.**
- `schoolUrlTemplate` (env: `NUXT_SCHOOL_URL_TEMPLATE`) — `https://{subdomain}.soma.co.ke` template; `{subdomain}` is replaced at runtime.

See [`.env.example`](.env.example) for the canonical list.

## Design specs (Phases 4 & 5 — shipped)

- [docs/onboarding-admin-flow.md](docs/onboarding-admin-flow.md) — admin-initiated school creation wizard (Phase 4, ✅ shipped: `/schools/new`).
- [docs/subscriptions-admin-spec.md](docs/subscriptions-admin-spec.md) — subscription tiers, school subscriptions, invoices (Phase 5, ✅ shipped: `/subscriptions`, `/invoices`, `/tiers`, and the school-detail Subscription tab). Renewal invoices are issued nightly at 02:00 EAT by `IssueRenewalInvoicesJob`.

## Conventions

- Comments only when WHY is non-obvious. Don't restate WHAT the code does.
- Time formatting via `date-fns`: `formatDistanceToNow` for relative, `format` for explicit. EAT timezone for any user-facing display (backend serves UTC).
- Money: format with `Intl.NumberFormat('en-KE', { style: 'currency', currency: 'KES' })`.
- One public Vue component per file.
- File-scoped TS namespaces (`~/features/{name}/...`) — don't deep-link into another feature's `infrastructure`.

## Troubleshooting

- **"useApi is not a function"** in a test: the test needs `// @vitest-environment nuxt`. Pure-domain tests run in node by default.
- **`useCookie` returns null** in a test for a value that should be set: that's a known test-env quirk; mock `useAuth` via `mockNuxtImport` instead of driving the cookie store.
- **Impersonation handoff 500s with "Impersonation secret not configured"**: set `NUXT_IMPERSONATION_TICKET_SECRET` to a non-empty string ≥ 16 chars.
- **Schools page is empty in dev**: backend may not be seeded. Run the backend seeder.
