import { describe, expect, it, vi } from 'vitest'
import type { SessionGateway } from '../ports'
import type { SchoolMe } from '~/features/auth/domain/types'
import { createGetMeUseCase } from '../getMeUseCase'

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

function me(overrides: Partial<SchoolMe> = {}): SchoolMe {
  return {
    sub: 'u_1',
    schoolId: 's_1',
    roleSlug: 'school_owner',
    permissions: [],
    features: [],
    ...overrides
  }
}

describe('getMeUseCase', () => {
  it('returns whatever the gateway returns', async () => {
    const expected = me({ permissions: ['students.read'] })
    const gateway = fakeGateway({ me: vi.fn().mockResolvedValue(expected) })

    const getMe = createGetMeUseCase(gateway)
    await expect(getMe()).resolves.toEqual(expected)
    expect(gateway.me).toHaveBeenCalledTimes(1)
  })

  it('propagates gateway errors', async () => {
    const gateway = fakeGateway({ me: vi.fn().mockRejectedValue(new Error('unauthorized')) })

    const getMe = createGetMeUseCase(gateway)
    await expect(getMe()).rejects.toThrow('unauthorized')
  })
})
