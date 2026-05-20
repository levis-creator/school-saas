import { describe, expect, it, vi } from 'vitest'
import type { SchoolFeatureOverridesGateway, UpsertSchoolFeatureOverrideInput } from '../ports'
import { createUpsertSchoolFeatureOverrideUseCase } from '../upsertSchoolFeatureOverrideUseCase'
import { MissingMaintenanceMessageError, StaleMaintenanceMessageError } from '../../domain/errors'
import type { SchoolFeatureOverride } from '../../domain/types'

const sampleRow: SchoolFeatureOverride = {
  featureCode: 'feature:reports',
  state: 'Default',
  maintenanceMessage: null,
  updatedAt: null,
  updatedBy: null
}

function gateway(overrides: Partial<SchoolFeatureOverridesGateway> = {}): SchoolFeatureOverridesGateway {
  return {
    list: vi.fn(),
    upsert: vi.fn().mockResolvedValue(sampleRow),
    ...overrides
  }
}

const schoolId = '11111111-1111-1111-1111-111111111111'

describe('upsertSchoolFeatureOverrideUseCase', () => {
  it('passes through a valid force-disable with a trimmed message', async () => {
    const gw = gateway()
    const upsert = createUpsertSchoolFeatureOverrideUseCase(gw)

    await upsert(schoolId, 'feature:reports', {
      state: 'ForceDisabled',
      maintenanceMessage: '  Migration in progress  '
    })

    expect(gw.upsert).toHaveBeenCalledWith(schoolId, 'feature:reports', {
      state: 'ForceDisabled',
      maintenanceMessage: 'Migration in progress'
    })
  })

  it('passes through reset-to-default with a null message', async () => {
    const gw = gateway()
    const upsert = createUpsertSchoolFeatureOverrideUseCase(gw)

    await upsert(schoolId, 'feature:reports', {
      state: 'Default',
      maintenanceMessage: null
    })

    expect(gw.upsert).toHaveBeenCalledWith(schoolId, 'feature:reports', {
      state: 'Default',
      maintenanceMessage: null
    })
  })

  it('normalises an empty-string maintenance message to null when resetting to default', async () => {
    const gw = gateway()
    const upsert = createUpsertSchoolFeatureOverrideUseCase(gw)

    await upsert(schoolId, 'feature:reports', {
      state: 'Default',
      maintenanceMessage: '   '
    })

    expect(gw.upsert).toHaveBeenCalledWith(schoolId, 'feature:reports', {
      state: 'Default',
      maintenanceMessage: null
    })
  })

  it('throws when force-disabling without a message', async () => {
    const gw = gateway()
    const upsert = createUpsertSchoolFeatureOverrideUseCase(gw)

    const input: UpsertSchoolFeatureOverrideInput = { state: 'ForceDisabled', maintenanceMessage: '   ' }

    await expect(upsert(schoolId, 'feature:reports', input))
      .rejects.toBeInstanceOf(MissingMaintenanceMessageError)
    expect(gw.upsert).not.toHaveBeenCalled()
  })

  it('throws when supplying a message with a non-disabled state', async () => {
    const gw = gateway()
    const upsert = createUpsertSchoolFeatureOverrideUseCase(gw)

    const input: UpsertSchoolFeatureOverrideInput = {
      state: 'Default',
      maintenanceMessage: 'Stale message'
    }

    await expect(upsert(schoolId, 'feature:reports', input))
      .rejects.toBeInstanceOf(StaleMaintenanceMessageError)
    expect(gw.upsert).not.toHaveBeenCalled()
  })
})
