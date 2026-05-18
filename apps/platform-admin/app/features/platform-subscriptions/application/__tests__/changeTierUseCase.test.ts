import { describe, expect, it, vi } from 'vitest'
import { SubscriptionStatus, type PlatformSubscription } from '~/features/platform-subscriptions/domain/types'
import { SubscriptionRequiresTierError } from '~/features/platform-subscriptions/domain/errors'
import type { SubscriptionsGateway } from '../ports'
import { createChangeTierUseCase } from '../changeTierUseCase'

function fakeSub(): PlatformSubscription {
  return {
    id: 'sub_1',
    schoolId: 'sch_1',
    schoolSubdomain: 'kilimani',
    schoolName: 'Kilimani Demo',
    tierSlug: 'pro',
    tierName: 'Pro',
    monthlyPriceKes: 9000,
    status: SubscriptionStatus.Active,
    startedAt: '2026-05-17T00:00:00Z',
    currentPeriodEndsAt: null,
    cancelledAt: null,
    openInvoicesCount: 0
  }
}

function gateway(overrides: Partial<SubscriptionsGateway> = {}): SubscriptionsGateway {
  return {
    list: vi.fn(),
    get: vi.fn(),
    getForSchool: vi.fn(),
    listTiers: vi.fn(),
    create: vi.fn(),
    changeTier: vi.fn().mockResolvedValue(fakeSub()),
    suspend: vi.fn(),
    reactivate: vi.fn(),
    cancel: vi.fn(),
    ...overrides
  }
}

describe('changeTierUseCase', () => {
  it('rejects when tierSlug is missing', async () => {
    const gw = gateway()
    const change = createChangeTierUseCase(gw)
    await expect(change('sub_1', { tierSlug: '' })).rejects.toBeInstanceOf(SubscriptionRequiresTierError)
    expect(gw.changeTier).not.toHaveBeenCalled()
  })

  it('trims the slug and forwards', async () => {
    const gw = gateway()
    const change = createChangeTierUseCase(gw)
    await change('sub_1', { tierSlug: '  enterprise  ' })
    expect(gw.changeTier).toHaveBeenCalledWith('sub_1', { tierSlug: 'enterprise' })
  })
})
