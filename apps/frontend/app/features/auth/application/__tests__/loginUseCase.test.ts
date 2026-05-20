import { describe, expect, it, vi } from 'vitest'
import type { SessionGateway } from '../ports'
import type { SchoolSession } from '~/features/auth/domain/types'
import { InvalidCredentialsError } from '~/features/auth/domain/errors'
import { createLoginUseCase } from '../loginUseCase'

function fakeGateway(overrides: Partial<SessionGateway> = {}): SessionGateway {
  return {
    get: vi.fn(),
    login: vi.fn(),
    logout: vi.fn(),
    end: vi.fn(),
    me: vi.fn(),
    ...overrides
  }
}

function session(overrides: Partial<SchoolSession> = {}): SchoolSession {
  return {
    expiresAt: new Date(Date.now() + 60_000).toISOString(),
    schoolId: 's_1',
    userId: 'u_1',
    roleSlug: 'school_owner',
    permissions: [],
    features: [],
    impersonating: false,
    ...overrides
  }
}

describe('loginUseCase', () => {
  it('returns the session the gateway resolves with', async () => {
    const expected = session({ schoolId: 's_acme' })
    const gateway = fakeGateway({ login: vi.fn().mockResolvedValue(expected) })

    const login = createLoginUseCase(gateway)
    await expect(login('owner@acme.co.ke', 'hunter2')).resolves.toEqual(expected)
    expect(gateway.login).toHaveBeenCalledWith('owner@acme.co.ke', 'hunter2')
  })

  it('propagates domain errors verbatim', async () => {
    const gateway = fakeGateway({ login: vi.fn().mockRejectedValue(new InvalidCredentialsError()) })

    const login = createLoginUseCase(gateway)
    await expect(login('owner@acme.co.ke', 'wrong')).rejects.toBeInstanceOf(InvalidCredentialsError)
  })
})
