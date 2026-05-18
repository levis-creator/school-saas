import { describe, expect, it, vi } from 'vitest'
import type { AuthGateway } from '../ports'
import type { PlatformMe } from '~/features/auth/domain/types'
import { createGetMeUseCase } from '../getMeUseCase'

function me(overrides: Partial<PlatformMe> = {}): PlatformMe {
  return {
    sub: 'u_1',
    roleId: 'r_1',
    roleSlug: 'super_admin',
    email: 'op@soma.co.ke',
    firstName: 'Op',
    lastName: 'Erator',
    permissions: [],
    ...overrides
  }
}

describe('getMeUseCase', () => {
  it('returns whatever the gateway returns', async () => {
    const expected = me({ permissions: ['platform.schools.read'] })
    const gateway: AuthGateway = {
      login: vi.fn(),
      logout: vi.fn(),
      me: vi.fn().mockResolvedValue(expected)
    }
    const getMe = createGetMeUseCase(gateway)

    await expect(getMe()).resolves.toEqual(expected)
    expect(gateway.me).toHaveBeenCalledTimes(1)
  })

  it('propagates gateway errors', async () => {
    const gateway: AuthGateway = {
      login: vi.fn(),
      logout: vi.fn(),
      me: vi.fn().mockRejectedValue(new Error('unauthorized'))
    }
    const getMe = createGetMeUseCase(gateway)
    await expect(getMe()).rejects.toThrow('unauthorized')
  })
})
