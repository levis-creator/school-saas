import { readSchoolSessionCookie, toClientSafe, type ClientSafeSchoolSession } from '~~/server/features/auth/sessionCookie'

// Read-through to the httpOnly school session cookie. Returns the safe
// projection (no access token) — the client uses this to decide whether to
// render the impersonation banner and what to show in it.
//
// Status code is always 200; null vs. session-shape is the signal. Avoids
// 401 ceremony because there's no real "school login" flow yet and the
// dashboard renders fine without a session.
export default defineEventHandler((event): ClientSafeSchoolSession | null => {
  const session = readSchoolSessionCookie(event)
  return session ? toClientSafe(session) : null
})
