import type { SessionGateway } from '~/features/auth/application/ports'

export type LogoutUseCase = () => Promise<void>

// Asks the server to revoke the refresh token AND clear the cookie. The
// caller decides where to navigate (usually /login) — keeping the navigation
// out of the use case lets tests + non-Vue contexts use it directly.
export function createLogoutUseCase(gateway: SessionGateway): LogoutUseCase {
  return () => gateway.logout()
}
