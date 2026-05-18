import { describe, expect, it, vi } from 'vitest'
import type { SchoolsGateway } from '../ports'
import { MissingSuspendReasonError } from '~/features/platform-schools/domain/errors'
import { createSuspendSchoolUseCase } from '../suspendSchoolUseCase'

function gateway(overrides: Partial<SchoolsGateway> = {}): SchoolsGateway {
  return {
    list: vi.fn(),
    get: vi.fn(),
    create: vi.fn(),
    checkSubdomain: vi.fn(),
    resendInvite: vi.fn(),
    suspend: vi.fn().mockResolvedValue(undefined),
    reactivate: vi.fn(),
    ...overrides
  }
}

describe('suspendSchoolUseCase', () => {
  it('rejects an empty reason without hitting the gateway', async () => {
    const gw = gateway()
    const suspend = createSuspendSchoolUseCase(gw)
    await expect(suspend('sch_1', { reason: '' })).rejects.toBeInstanceOf(MissingSuspendReasonError)
    expect(gw.suspend).not.toHaveBeenCalled()
  })

  it('rejects a whitespace-only reason without hitting the gateway', async () => {
    const gw = gateway()
    const suspend = createSuspendSchoolUseCase(gw)
    await expect(suspend('sch_1', { reason: '   ' })).rejects.toBeInstanceOf(MissingSuspendReasonError)
    expect(gw.suspend).not.toHaveBeenCalled()
  })

  it('trims the reason and forwards to the gateway', async () => {
    const gw = gateway()
    const suspend = createSuspendSchoolUseCase(gw)
    await suspend('sch_1', { reason: '  non-payment  ' })
    expect(gw.suspend).toHaveBeenCalledWith('sch_1', { reason: 'non-payment' })
  })

  it('propagates gateway errors', async () => {
    const gw = gateway({ suspend: vi.fn().mockRejectedValue(new Error('boom')) })
    const suspend = createSuspendSchoolUseCase(gw)
    await expect(suspend('sch_1', { reason: 'because' })).rejects.toThrow('boom')
  })
})
