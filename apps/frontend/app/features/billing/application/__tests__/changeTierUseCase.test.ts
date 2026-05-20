import { describe, expect, it, vi } from 'vitest'
import type { BillingGateway } from '../ports'
import { createChangeTierUseCase } from '../changeTierUseCase'
import {
  MissingTargetTierError,
  SameTierSelectedError
} from '~/features/billing/domain/errors'
import { SubscriptionStatus } from '~/features/billing/domain/types'

function gateway(overrides: Partial<BillingGateway> = {}): BillingGateway {
  return {
    getSubscription: vi.fn(),
    listTiers: vi.fn(),
    changeTier: vi.fn(),
    ...overrides
  }
}

const sampleState = {
  subscriptionId: 'sub_1',
  tierSlug: 'growth',
  tierName: 'Growth',
  monthlyPriceKes: 9000,
  status: SubscriptionStatus.Active,
  startedAt: '2026-05-01T00:00:00Z',
  currentPeriodEndsAt: '2026-06-01T00:00:00Z',
  features: ['feature:bulk_sms']
}

describe('changeTierUseCase', () => {
  it('rejects when the target slug is empty without hitting the gateway', async () => {
    const changeTier = vi.fn()
    const useCase = createChangeTierUseCase(gateway({ changeTier }))

    await expect(useCase({ targetTierSlug: '   ' }, { tierSlug: 'starter' }))
      .rejects.toBeInstanceOf(MissingTargetTierError)
    expect(changeTier).not.toHaveBeenCalled()
  })

  it('rejects when the target slug matches the current tier', async () => {
    const changeTier = vi.fn()
    const useCase = createChangeTierUseCase(gateway({ changeTier }))

    await expect(useCase({ targetTierSlug: 'STARTER' }, { tierSlug: 'starter' }))
      .rejects.toBeInstanceOf(SameTierSelectedError)
    expect(changeTier).not.toHaveBeenCalled()
  })

  it('normalises the slug and forwards to the gateway', async () => {
    const changeTier = vi.fn().mockResolvedValue(sampleState)
    const useCase = createChangeTierUseCase(gateway({ changeTier }))

    const result = await useCase({ targetTierSlug: '  Growth  ' }, { tierSlug: 'starter' })

    expect(result).toEqual(sampleState)
    expect(changeTier).toHaveBeenCalledWith({ targetTierSlug: 'growth' })
  })

  it('propagates gateway errors', async () => {
    const changeTier = vi.fn().mockRejectedValue(new Error('409'))
    const useCase = createChangeTierUseCase(gateway({ changeTier }))

    await expect(useCase({ targetTierSlug: 'pro' }, { tierSlug: 'starter' }))
      .rejects.toThrow('409')
  })
})
