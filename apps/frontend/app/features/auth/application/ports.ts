import type { SchoolMe, SchoolSession } from '~/features/auth/domain/types'

// Outbound port for the school session. Five operations:
// - get(): read current session from the Nuxt server (which has the httpOnly cookie).
// - login(): exchange email/password for a session (server sets the cookie).
// - logout(): server clears the cookie + revokes the refresh token.
// - end(): cookie-only "end this session" used by the impersonation banner.
// - me(): authoritative server-side view of the current user (permissions etc).
//
// Implementations live in features/auth/infrastructure.
export interface SessionGateway {
  get(): Promise<SchoolSession | null>
  login(email: string, password: string): Promise<SchoolSession>
  logout(): Promise<void>
  end(): Promise<{ redirectUrl: string }>
  me(): Promise<SchoolMe>
}
