import type { SchoolMe } from '~/features/auth/domain/types'
import type { SessionGateway } from '~/features/auth/application/ports'

export type GetMeUseCase = () => Promise<SchoolMe>

// Reads the authoritative view of "who am I" from the backend so the cookie
// session can be reconciled when permissions/features change mid-session.
// Errors propagate; callers decide whether to log out on 401 vs. surface a
// soft error.
export function createGetMeUseCase(gateway: SessionGateway): GetMeUseCase {
  return () => gateway.me()
}
