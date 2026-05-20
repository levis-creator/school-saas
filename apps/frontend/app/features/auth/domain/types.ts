// Client-visible school session. Mirrors server/features/auth/sessionCookie.ts
// ClientSafeSchoolSession — kept duplicated rather than imported because the
// frontend `app/` and `server/` boundaries don't share types directly.
//
// `impersonating === true` means the session was created by a platform
// operator via the admin handoff flow. Renders the banner.
//
// roleSlug/permissions/features are filled by the real-login flow and may be
// absent for legacy impersonation cookies — UI code must tolerate that.
export interface SchoolSession {
  expiresAt: string
  schoolId: string
  userId: string
  roleSlug?: string
  permissions?: readonly string[]
  features?: readonly string[]
  impersonating: boolean
  platformUserId?: string
}

// The /me payload as the school dashboard understands it. Matches the
// backend Soma.Modules.Identity.Controllers.MeController response shape,
// renamed to camelCase by ofetch when it lands on the client.
export interface SchoolMe {
  sub: string
  schoolId: string
  roleSlug: string
  permissions: readonly string[]
  features: readonly string[]
}

export function isSessionActive(session: SchoolSession | null, now: Date = new Date()): boolean {
  if (!session?.expiresAt) return false
  return new Date(session.expiresAt).getTime() > now.getTime()
}
