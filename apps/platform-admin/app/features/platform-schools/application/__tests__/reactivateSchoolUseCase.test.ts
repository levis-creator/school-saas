import { describe, expect, it, vi } from 'vitest'
import type { SchoolsGateway } from '../ports'
import { createReactivateSchoolUseCase } from '../reactivateSchoolUseCase'

function gateway(overrides: Partial<SchoolsGateway> = {}): SchoolsGateway {
  return {
    list: vi.fn(),
    get: vi.fn(),
    create: vi.fn(),
    checkSubdomain: vi.fn(),
    resendInvite: vi.fn(),
    suspend: vi.fn(),
    reactivate: vi.fn().mockResolvedValue(undefined),
    ...overrides
  }
}

describe('reactivateSchoolUseCase', () => {
  it('forwards the id to the gateway', async () => {
    const gw = gateway()
    const reactivate = createReactivateSchoolUseCase(gw)
    await reactivate('sch_42')
    expect(gw.reactivate).toHaveBeenCalledWith('sch_42')
  })

  it('propagates gateway errors', async () => {
    const gw = gateway({ reactivate: vi.fn().mockRejectedValue(new Error('conflict')) })
    const reactivate = createReactivateSchoolUseCase(gw)
    await expect(reactivate('sch_1')).rejects.toThrow('conflict')
  })
})
