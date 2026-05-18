import { describe, expect, it, vi } from 'vitest'
import type { ImpersonationGateway } from '../ports'
import type { ImpersonationTokenResponse } from '~/features/platform-impersonation/domain/types'
import { MissingImpersonationReasonError } from '~/features/platform-impersonation/domain/errors'
import { createStartImpersonationUseCase } from '../startImpersonationUseCase'

function token(overrides: Partial<ImpersonationTokenResponse> = {}): ImpersonationTokenResponse {
  return {
    accessToken: 'school-jwt-xyz',
    expiresAt: new Date(Date.now() + 15 * 60 * 1000).toISOString(),
    schoolId: 'sch_1',
    userId: 'usr_42',
    platformUserId: 'plat_99',
    ...overrides
  }
}

function gateway(overrides: Partial<ImpersonationGateway> = {}): ImpersonationGateway {
  return {
    start: vi.fn().mockResolvedValue(token()),
    handoff: vi.fn().mockResolvedValue({ redirectUrl: 'http://kilimani.lvh.me:3000/api/impersonate/accept?ticket=abc' }),
    ...overrides
  }
}

describe('startImpersonationUseCase', () => {
  it('rejects an empty reason without hitting the gateway', async () => {
    const gw = gateway()
    const start = createStartImpersonationUseCase(gw)
    await expect(
      start({ schoolId: 'sch_1', subdomain: 'kilimani', userId: 'usr_1', reason: '' })
    ).rejects.toBeInstanceOf(MissingImpersonationReasonError)
    expect(gw.start).not.toHaveBeenCalled()
    expect(gw.handoff).not.toHaveBeenCalled()
  })

  it('rejects a whitespace-only reason', async () => {
    const gw = gateway()
    const start = createStartImpersonationUseCase(gw)
    await expect(
      start({ schoolId: 'sch_1', subdomain: 'kilimani', userId: 'usr_1', reason: '  ' })
    ).rejects.toBeInstanceOf(MissingImpersonationReasonError)
    expect(gw.start).not.toHaveBeenCalled()
  })

  it('trims the reason, calls start then handoff, returns the redirect URL', async () => {
    const issued = token()
    const gw = gateway({
      start: vi.fn().mockResolvedValue(issued),
      handoff: vi.fn().mockResolvedValue({ redirectUrl: 'http://kilimani.lvh.me:3000/api/impersonate/accept?ticket=t1' })
    })
    const start = createStartImpersonationUseCase(gw)

    const result = await start({
      schoolId: 'sch_1',
      subdomain: 'kilimani',
      userId: 'usr_42',
      reason: '  ticket #4821  '
    })

    expect(gw.start).toHaveBeenCalledWith({ schoolId: 'sch_1', userId: 'usr_42', reason: 'ticket #4821' })
    expect(gw.handoff).toHaveBeenCalledWith({ token: issued, subdomain: 'kilimani' })
    expect(result).toEqual({ redirectUrl: 'http://kilimani.lvh.me:3000/api/impersonate/accept?ticket=t1' })
  })

  it('propagates backend errors from start without calling handoff', async () => {
    const gw = gateway({
      start: vi.fn().mockRejectedValue(new Error('forbidden')),
      handoff: vi.fn()
    })
    const start = createStartImpersonationUseCase(gw)
    await expect(
      start({ schoolId: 'sch_1', subdomain: 'kilimani', userId: 'usr_1', reason: 'because' })
    ).rejects.toThrow('forbidden')
    expect(gw.handoff).not.toHaveBeenCalled()
  })
})
