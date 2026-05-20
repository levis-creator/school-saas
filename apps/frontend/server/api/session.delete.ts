import { clearSchoolSessionCookie, readSchoolSessionCookie } from '~~/server/features/auth/sessionCookie'

// Ends the current school session. For impersonation that means returning
// the operator to the admin app where they started; for a real-school login
// it clears the cookie and tells the client to bounce to /login.
//
// Returns the URL the client should navigate to. Doesn't 302 server-side
// because the client needs to know whether it's bouncing cross-origin.
//
// NOTE: this endpoint is the cookie-only fast path used by the impersonation
// "end" button. Real logout that also revokes the refresh token goes through
// POST /api/auth/logout.
export default defineEventHandler((event): { redirectUrl: string } => {
  const session = readSchoolSessionCookie(event)
  clearSchoolSessionCookie(event)

  if (session?.platformUserId) {
    // Impersonation session — send the operator back to where they started.
    const { adminApiBase } = useRuntimeConfig(event)
    return { redirectUrl: `${adminApiBase}/schools` }
  }

  // Regular school session — bounce to login on the same origin.
  return { redirectUrl: '/login' }
})
