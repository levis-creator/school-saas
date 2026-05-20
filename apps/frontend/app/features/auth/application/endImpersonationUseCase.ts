import type { SessionGateway } from '~/features/auth/application/ports'

export type EndImpersonationUseCase = () => Promise<{ redirectUrl: string }>

// Ends the active session by asking the server to clear the cookie. Returns
// the URL the caller should navigate to (cross-origin back to admin if this
// was an impersonation; same-origin '/' otherwise — server decides).
export function createEndImpersonationUseCase(gateway: SessionGateway): EndImpersonationUseCase {
  return () => gateway.end()
}
