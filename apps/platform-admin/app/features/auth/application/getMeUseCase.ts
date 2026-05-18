import type { AuthGateway } from '~/features/auth/application/ports'
import type { PlatformMe } from '~/features/auth/domain/types'

export type GetMeUseCase = () => Promise<PlatformMe>

// Reads the authoritative view of "who am I" from the backend so the cookie
// session can be reconciled when permissions or role have changed mid-session.
// Errors propagate; callers decide whether to log out on 401 vs. surface a
// soft error.
export function createGetMeUseCase(gateway: AuthGateway): GetMeUseCase {
  return () => gateway.me()
}
