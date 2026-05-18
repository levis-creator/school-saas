import type { PlatformSession } from '~/features/auth/domain/types'
import type { AuthGateway, SessionStore } from '~/features/auth/application/ports'

export type LoginUseCase = (email: string, password: string) => Promise<PlatformSession>

// Composing two ports: ask the gateway, persist the result. Errors propagate;
// the gateway maps transport-level failures to domain errors before they arrive.
export function createLoginUseCase(gateway: AuthGateway, store: SessionStore): LoginUseCase {
  return async (email, password) => {
    const session = await gateway.login(email, password)
    store.set(session)
    return session
  }
}
