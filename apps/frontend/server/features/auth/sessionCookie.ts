import type { H3Event } from 'h3'

// School-side session cookie. Host-only (no `domain` attribute) so it stays
// scoped to the specific subdomain and isn't visible to the admin host or any
// other tenant. SameSite=Lax survives the GET top-level redirect from the
// admin handoff. httpOnly keeps JS off it; secure outside dev.
//
// Carries BOTH the access token and (when present) the refresh token. The
// refresh token is optional: impersonation sessions are short-lived and don't
// receive one; real-login sessions do, and use it to call /auth/logout +
// (future) silent refresh.
const COOKIE_NAME = 'soma_school_session'

// Full server-side shape — includes the access + refresh tokens. NEVER
// serialized to the client; if a client surface needs to know the session is
// active, it reads the safe subset via `toClientSafe` below.
export interface SchoolSessionCookie {
  accessToken: string
  refreshToken?: string
  expiresAt: string
  schoolId: string
  userId: string
  roleSlug?: string
  permissions?: readonly string[]
  features?: readonly string[]
  platformUserId?: string
}

// Client-visible projection — strips the tokens. Code paths that need the
// access token live on the Nuxt server (this app's /api/* routes) where they
// read the full cookie directly.
export interface ClientSafeSchoolSession {
  expiresAt: string
  schoolId: string
  userId: string
  roleSlug?: string
  permissions?: readonly string[]
  features?: readonly string[]
  impersonating: boolean
  platformUserId?: string
}

export function setSchoolSessionCookie(event: H3Event, payload: SchoolSessionCookie): void {
  const maxAgeSeconds = Math.max(
    0,
    Math.floor((new Date(payload.expiresAt).getTime() - Date.now()) / 1000)
  )
  setCookie(event, COOKIE_NAME, JSON.stringify(payload), {
    httpOnly: true,
    secure: !import.meta.dev,
    sameSite: 'lax',
    path: '/',
    maxAge: maxAgeSeconds
  })
}

export function readSchoolSessionCookie(event: H3Event): SchoolSessionCookie | null {
  const raw = getCookie(event, COOKIE_NAME)
  if (!raw) return null
  let parsed: SchoolSessionCookie
  try {
    parsed = JSON.parse(raw) as SchoolSessionCookie
  } catch {
    return null
  }
  if (
    typeof parsed.accessToken !== 'string'
    || typeof parsed.expiresAt !== 'string'
    || typeof parsed.schoolId !== 'string'
    || typeof parsed.userId !== 'string'
  ) {
    return null
  }
  // Treat an expired cookie as "no session". The browser also drops it
  // automatically once maxAge passes, but a clock-skew window can leave a
  // stale row visible — short-circuit here so callers don't have to.
  if (new Date(parsed.expiresAt).getTime() <= Date.now()) return null
  return parsed
}

export function clearSchoolSessionCookie(event: H3Event): void {
  deleteCookie(event, COOKIE_NAME, { path: '/' })
}

export function toClientSafe(session: SchoolSessionCookie): ClientSafeSchoolSession {
  return {
    expiresAt: session.expiresAt,
    schoolId: session.schoolId,
    userId: session.userId,
    roleSlug: session.roleSlug,
    permissions: session.permissions,
    features: session.features,
    impersonating: typeof session.platformUserId === 'string' && session.platformUserId.length > 0,
    platformUserId: session.platformUserId
  }
}
