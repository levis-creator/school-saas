import { describe, expect, it, vi } from 'vitest'
import { MissingSuspendReasonError, MissingCancelReasonError } from '~/features/platform-subscriptions/domain/errors'
import type { SubscriptionsGateway } from '../ports'
import { createSuspendSubscriptionUseCase } from '../suspendSubscriptionUseCase'
import { createCancelSubscriptionUseCase } from '../cancelSubscriptionUseCase'
import { createReactivateSubscriptionUseCase } from '../reactivateSubscriptionUseCase'

function gateway(overrides: Partial<SubscriptionsGateway> = {}): SubscriptionsGateway {
  return {
    list: vi.fn(),
    get: vi.fn(),
    getForSchool: vi.fn(),
    listTiers: vi.fn(),
    create: vi.fn(),
    changeTier: vi.fn(),
    suspend: vi.fn().mockResolvedValue(undefined),
    reactivate: vi.fn().mockResolvedValue(undefined),
    cancel: vi.fn().mockResolvedValue(undefined),
    ...overrides
  }
}

describe('suspendSubscriptionUseCase', () => {
  it('rejects empty / whitespace reasons without hitting the gateway', async () => {
    const gw = gateway()
    const suspend = createSuspendSubscriptionUseCase(gw)
    await expect(suspend('sub_1', { reason: '' })).rejects.toBeInstanceOf(MissingSuspendReasonError)
    await expect(suspend('sub_1', { reason: '   ' })).rejects.toBeInstanceOf(MissingSuspendReasonError)
    expect(gw.suspend).not.toHaveBeenCalled()
  })

  it('trims and forwards the reason', async () => {
    const gw = gateway()
    const suspend = createSuspendSubscriptionUseCase(gw)
    await suspend('sub_1', { reason: '  unpaid  ' })
    expect(gw.suspend).toHaveBeenCalledWith('sub_1', { reason: 'unpaid' })
  })
})

describe('cancelSubscriptionUseCase', () => {
  it('rejects empty reasons', async () => {
    const gw = gateway()
    const cancel = createCancelSubscriptionUseCase(gw)
    await expect(cancel('sub_1', { reason: '' })).rejects.toBeInstanceOf(MissingCancelReasonError)
    expect(gw.cancel).not.toHaveBeenCalled()
  })

  it('forwards trimmed reason', async () => {
    const gw = gateway()
    const cancel = createCancelSubscriptionUseCase(gw)
    await cancel('sub_1', { reason: ' going out of business ' })
    expect(gw.cancel).toHaveBeenCalledWith('sub_1', { reason: 'going out of business' })
  })
})

describe('reactivateSubscriptionUseCase', () => {
  it('delegates to the gateway with the id', async () => {
    const gw = gateway()
    const reactivate = createReactivateSubscriptionUseCase(gw)
    await reactivate('sub_1')
    expect(gw.reactivate).toHaveBeenCalledWith('sub_1')
  })
})
