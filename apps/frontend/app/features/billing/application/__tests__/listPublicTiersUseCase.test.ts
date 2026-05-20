import { describe, expect, it, vi } from 'vitest'
import type { BillingGateway } from '../ports'
import { createListPublicTiersUseCase } from '../listPublicTiersUseCase'
import type { PublicTier } from '~/features/billing/domain/types'

function tier(overrides: Partial<PublicTier> = {}): PublicTier {
  return {
    slug: 'starter',
    name: 'Starter',
    monthlyPriceKes: 5000,
    features: [],
    sortOrder: 0,
    isActive: true,
    maxStudents: 100,
    maxStaff: 10,
    ...overrides
  }
}

function gateway(listTiers: BillingGateway['listTiers']): BillingGateway {
  return {
    getSubscription: vi.fn(),
    listTiers,
    changeTier: vi.fn()
  }
}

describe('listPublicTiersUseCase', () => {
  it('filters inactive tiers out', async () => {
    const listTiers = vi.fn().mockResolvedValue([
      tier({ slug: 'starter', sortOrder: 0 }),
      tier({ slug: 'legacy', sortOrder: 5, isActive: false }),
      tier({ slug: 'pro', sortOrder: 2 })
    ])
    const useCase = createListPublicTiersUseCase(gateway(listTiers))

    const result = await useCase()
    expect(result.map(t => t.slug)).toEqual(['starter', 'pro'])
  })

  it('sorts by sortOrder ascending', async () => {
    const listTiers = vi.fn().mockResolvedValue([
      tier({ slug: 'pro', sortOrder: 2 }),
      tier({ slug: 'starter', sortOrder: 0 }),
      tier({ slug: 'growth', sortOrder: 1 })
    ])
    const useCase = createListPublicTiersUseCase(gateway(listTiers))

    const result = await useCase()
    expect(result.map(t => t.slug)).toEqual(['starter', 'growth', 'pro'])
  })

  it('propagates gateway errors', async () => {
    const listTiers = vi.fn().mockRejectedValue(new Error('boom'))
    const useCase = createListPublicTiersUseCase(gateway(listTiers))

    await expect(useCase()).rejects.toThrow('boom')
  })
})
