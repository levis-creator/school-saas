import type { SchoolSession } from '~/features/auth/domain/types'
import type { SessionGateway } from '~/features/auth/application/ports'

export type LoginUseCase = (email: string, password: string) => Promise<SchoolSession>

// Thin use case: delegate to the gateway. The cookie is set server-side, so
// there's no client-side persistence step (unlike platform-admin, which keeps
// a JS-readable session cookie). Domain errors propagate; the gateway maps
// transport-level failures to typed errors before they arrive.
export function createLoginUseCase(gateway: SessionGateway): LoginUseCase {
  return (email, password) => gateway.login(email, password)
}
