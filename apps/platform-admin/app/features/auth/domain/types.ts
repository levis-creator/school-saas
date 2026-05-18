export type PlatformRoleSlug
  = | 'super_admin'
    | 'support_agent'
    | 'billing_manager'
    | 'technical_admin'
    | 'content_manager'

// Pure domain entity — the session as the platform admin app understands it.
// No transport details, no cookie/storage concerns.
export interface PlatformSession {
  accessToken: string
  expiresAt: string
  roleSlug: PlatformRoleSlug
  permissions: readonly string[]
  features: readonly string[]
}

// The /platform/me payload — what the backend reports the JWT currently encodes
// plus the operator's profile (loaded from platform_users). Used to reconcile
// the cookie session against fresh server-side state (e.g. after an operator's
// role/permissions are edited mid-session) and to render the profile page.
export interface PlatformMe {
  sub: string
  roleId: string
  roleSlug: PlatformRoleSlug
  email: string
  firstName: string
  lastName: string
  permissions: readonly string[]
}

export function isSessionActive(session: PlatformSession | null, now: Date = new Date()): boolean {
  if (!session?.accessToken || !session.expiresAt) return false
  return new Date(session.expiresAt).getTime() > now.getTime()
}
