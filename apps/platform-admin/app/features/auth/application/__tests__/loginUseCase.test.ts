import { describe, expect, it, vi } from 'vitest'
import type { AuthGateway, SessionStore } from '../ports'
import type { PlatformSession } from '~/features/auth/domain/types'
import { InvalidCredentialsError } from '~/features/auth/domain/errors'
import { createLoginUseCase } from '../loginUseCase'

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

function session(overrides: Partial<PlatformSession> = {}): PlatformSession {
  return {
    accessToken: 'tok-abc',
    expiresAt: new Date(Date.now() + 60_000).toISOString(),
    roleSlug: 'super_admin',
    permissions: [],
    features: [],
    ...overrides
  }
}

describe('loginUseCase', () => {
  it('persists the session returned by the gateway', async () => {
    const expected = session({ accessToken: 'tok-xyz' })
    const gateway: AuthGateway = {
      login: vi.fn().mockResolvedValue(expected),
      logout: vi.fn(),
      me: vi.fn()
    }
    const store = fakeStore()

    const login = createLoginUseCase(gateway, store)
    const result = await login('admin@soma.co.ke', 'hunter2')

    expect(result).toEqual(expected)
    expect(store.get()).toEqual(expected)
    expect(gateway.login).toHaveBeenCalledWith('admin@soma.co.ke', 'hunter2')
  })

  it('propagates domain errors from the gateway without touching the store', async () => {
    const gateway: AuthGateway = {
      login: vi.fn().mockRejectedValue(new InvalidCredentialsError()),
      logout: vi.fn(),
      me: vi.fn()
    }
    const initial = session({ accessToken: 'pre-existing' })
    const store = fakeStore(initial)

    const login = createLoginUseCase(gateway, store)
    await expect(login('admin@soma.co.ke', 'wrong')).rejects.toBeInstanceOf(InvalidCredentialsError)
    expect(store.get()).toBe(initial) // unchanged
  })
})
