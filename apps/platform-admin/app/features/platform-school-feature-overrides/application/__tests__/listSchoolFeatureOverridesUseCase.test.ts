import { describe, expect, it, vi } from 'vitest'
import type { SchoolFeatureOverride } from '../../domain/types'
import type { SchoolFeatureOverridesGateway } from '../ports'
import { createListSchoolFeatureOverridesUseCase } from '../listSchoolFeatureOverridesUseCase'

function gateway(overrides: Partial<SchoolFeatureOverridesGateway> = {}): SchoolFeatureOverridesGateway {
  return {
    list: vi.fn().mockResolvedValue([]),
    upsert: vi.fn(),
    ...overrides
  }
}

const schoolId = '11111111-1111-1111-1111-111111111111'

describe('listSchoolFeatureOverridesUseCase', () => {
  it('delegates to the gateway with the school id and returns its rows', async () => {
    const rows: SchoolFeatureOverride[] = [
      {
        featureCode: 'feature:reports',
        state: 'Default',
        maintenanceMessage: null,
        updatedAt: null,
        updatedBy: null
      }
    ]
    const gw = gateway({ list: vi.fn().mockResolvedValue(rows) })
    const list = createListSchoolFeatureOverridesUseCase(gw)

    const result = await list(schoolId)

    expect(result).toEqual(rows)
    expect(gw.list).toHaveBeenCalledWith(schoolId)
  })
})
