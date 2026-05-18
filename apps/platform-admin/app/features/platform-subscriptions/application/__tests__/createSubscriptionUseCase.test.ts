import { describe, expect, it, vi } from 'vitest'
import type { PlatformSubscription } from '~/features/platform-subscriptions/domain/types'
import { SubscriptionStatus } from '~/features/platform-subscriptions/domain/types'
import {
  SubscriptionRequiresSchoolError,
  SubscriptionRequiresTierError
} from '~/features/platform-subscriptions/domain/errors'
import type { SubscriptionsGateway } from '../ports'
import { createCreateSubscriptionUseCase } from '../createSubscriptionUseCase'

function fakeSub(overrides: Partial<PlatformSubscription> = {}): PlatformSubscription {
  return {
    id: 'sub_1',
    schoolId: 'sch_1',
    schoolSubdomain: 'kilimani',
    schoolName: 'Kilimani Demo',
    tierSlug: 'starter',
    tierName: 'Starter',
    monthlyPriceKes: 5000,
    status: SubscriptionStatus.Trial,
    startedAt: '2026-05-17T00:00:00Z',
    currentPeriodEndsAt: null,
    cancelledAt: null,
    openInvoicesCount: 0,
    ...overrides
  }
}

function gateway(overrides: Partial<SubscriptionsGateway> = {}): SubscriptionsGateway {
  return {
    list: vi.fn(),
    get: vi.fn(),
    getForSchool: vi.fn(),
    listTiers: vi.fn(),
    create: vi.fn().mockResolvedValue(fakeSub()),
    changeTier: vi.fn(),
    suspend: vi.fn(),
    reactivate: vi.fn(),
    cancel: vi.fn(),
    ...overrides
  }
}

describe('createSubscriptionUseCase', () => {
  it('rejects when schoolId is empty', async () => {
    const gw = gateway()
    const create = createCreateSubscriptionUseCase(gw)
    await expect(create({ schoolId: '', tierSlug: 'pro', status: SubscriptionStatus.Trial }))
      .rejects.toBeInstanceOf(SubscriptionRequiresSchoolError)
    expect(gw.create).not.toHaveBeenCalled()
  })

  it('rejects when tierSlug is empty or whitespace', async () => {
    const gw = gateway()
    const create = createCreateSubscriptionUseCase(gw)
    await expect(create({ schoolId: 'sch_1', tierSlug: '   ', status: SubscriptionStatus.Trial }))
      .rejects.toBeInstanceOf(SubscriptionRequiresTierError)
    expect(gw.create).not.toHaveBeenCalled()
  })

  it('trims the slug, normalises periodDays to null when missing, and forwards', async () => {
    const gw = gateway()
    const create = createCreateSubscriptionUseCase(gw)
    await create({ schoolId: 'sch_1', tierSlug: '  pro  ', status: SubscriptionStatus.Active })
    expect(gw.create).toHaveBeenCalledWith({
      schoolId: 'sch_1',
      tierSlug: 'pro',
      status: SubscriptionStatus.Active,
      periodDays: null
    })
  })

  it('passes periodDays through when provided', async () => {
    const gw = gateway()
    const create = createCreateSubscriptionUseCase(gw)
    await create({ schoolId: 'sch_1', tierSlug: 'pro', status: SubscriptionStatus.Trial, periodDays: 14 })
    expect(gw.create).toHaveBeenCalledWith(expect.objectContaining({ periodDays: 14 }))
  })

  it('propagates gateway errors', async () => {
    const gw = gateway({ create: vi.fn().mockRejectedValue(new Error('409')) })
    const create = createCreateSubscriptionUseCase(gw)
    await expect(create({ schoolId: 'sch_1', tierSlug: 'pro', status: SubscriptionStatus.Trial }))
      .rejects.toThrow('409')
  })
})
