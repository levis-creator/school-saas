import { describe, expect, it, vi } from 'vitest'
import type { FeatureOverridesGateway } from '../ports'
import { createListFeatureOverridesUseCase } from '../listFeatureOverridesUseCase'

function gateway(overrides: Partial<FeatureOverridesGateway> = {}): FeatureOverridesGateway {
  return {
    list: vi.fn().mockResolvedValue([]),
    update: vi.fn(),
    ...overrides
  }
}

describe('listFeatureOverridesUseCase', () => {
  it('delegates to the gateway and returns its rows', async () => {
    const rows = [
      { featureCode: 'feature:students', state: 'Default' as const, maintenanceMessage: null, updatedAt: null, updatedBy: null }
    ]
    const gw = gateway({ list: vi.fn().mockResolvedValue(rows) })
    const list = createListFeatureOverridesUseCase(gw)

    const result = await list()

    expect(result).toEqual(rows)
    expect(gw.list).toHaveBeenCalledOnce()
  })
})
