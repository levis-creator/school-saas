import { describe, expect, it, vi } from 'vitest'
import type { AuthGateway, SessionStore } from '../ports'
import type { PlatformSession } from '~/features/auth/domain/types'
import { createLogoutUseCase } from '../logoutUseCase'

function fakeStore(initial: PlatformSession | null = null) {
  let current: PlatformSession | null = initial
  const store: SessionStore = {
    get: () => current,
    set: (s) => {
      current = s
    }
  }
  return store
}

const dummy: PlatformSession = {
  accessToken: 'tok',
  expiresAt: new Date(Date.now() + 60_000).toISOString(),
  roleSlug: 'super_admin',
  permissions: [],
  features: []
}

describe('logoutUseCase', () => {
  it('clears the session and calls the gateway', async () => {
    const gateway: AuthGateway = {
      login: vi.fn(),
      logout: vi.fn().mockResolvedValue(undefined),
      me: vi.fn()
    }
    const store = fakeStore(dummy)

    const logout = createLogoutUseCase(gateway, store)
    await logout()

    expect(gateway.logout).toHaveBeenCalledOnce()
    expect(store.get()).toBeNull()
  })

  it('still clears the session if the gateway throws (best-effort)', async () => {
    const gateway: AuthGateway = {
      login: vi.fn(),
      logout: vi.fn().mockRejectedValue(new Error('network down')),
      me: vi.fn()
    }
    const store = fakeStore(dummy)

    const logout = createLogoutUseCase(gateway, store)
    await expect(logout()).resolves.toBeUndefined()
    expect(store.get()).toBeNull()
  })
})
