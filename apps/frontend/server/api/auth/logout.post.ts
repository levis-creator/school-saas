import { clearSchoolSessionCookie, readSchoolSessionCookie } from '~~/server/features/auth/sessionCookie'
import { buildUpstreamUrl } from '~~/server/utils/upstreamUrl'

// Best-effort logout: revoke the refresh token on the backend if we have one,
// then clear the cookie. We clear regardless of upstream success — a stale
// cookie pointing at a revoked token is the worse failure mode.
//
// Impersonation sessions have no refresh token; skip the upstream call.
export default defineEventHandler(async (event) => {
  const session = readSchoolSessionCookie(event)
  clearSchoolSessionCookie(event)

  if (session?.refreshToken) {
    try {
      await $fetch(buildUpstreamUrl(event, '/auth/logout'), {
        method: 'POST',
        body: { refreshToken: session.refreshToken }
      })
    } catch {
      // Logout is fire-and-forget — the cookie is already cleared. Backend
      // failure is logged on that side; nothing useful to do here.
    }
  }

  setResponseStatus(event, 204)
  return null
})
