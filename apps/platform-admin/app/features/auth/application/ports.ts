import type { PlatformMe, PlatformSession } from '~/features/auth/domain/types'

// Outbound port: anything that can talk to the upstream auth provider.
// Implementations live in features/auth/infrastructure (httpAuthGateway, etc.).
export interface AuthGateway {
  login(email: string, password: string): Promise<PlatformSession>
  logout(): Promise<void>
  me(): Promise<PlatformMe>
}

// Outbound port: anything that can persist the active session client-side.
// Real impl is cookieSessionStore; tests use a tiny in-memory fake.
export interface SessionStore {
  get(): PlatformSession | null
  set(session: PlatformSession | null): void
}
