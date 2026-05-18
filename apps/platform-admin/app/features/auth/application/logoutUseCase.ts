import type { AuthGateway, SessionStore } from '~/features/auth/application/ports'

export type LogoutUseCase = () => Promise<void>

// Logout is best-effort on the gateway: if the network call fails, we still
// clear the local session so the UI reflects "signed out" — leaving stale
// session data after a logout is the worse failure mode.
export function createLogoutUseCase(gateway: AuthGateway, store: SessionStore): LogoutUseCase {
  return async () => {
    try {
      await gateway.logout()
    } catch {
      // swallowed intentionally
    }
    store.set(null)
  }
}
