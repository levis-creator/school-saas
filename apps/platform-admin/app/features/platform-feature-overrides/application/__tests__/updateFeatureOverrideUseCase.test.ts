import { describe, expect, it, vi } from 'vitest'
import type { FeatureOverridesGateway, UpdateFeatureOverrideInput } from '../ports'
import { createUpdateFeatureOverrideUseCase } from '../updateFeatureOverrideUseCase'
import { MissingMaintenanceMessageError, StaleMaintenanceMessageError } from '../../domain/errors'
import type { FeatureOverride } from '../../domain/types'

const sampleRow: FeatureOverride = {
  featureCode: 'feature:whatsapp',
  state: 'Default',
  maintenanceMessage: null,
  updatedAt: null,
  updatedBy: null
}

function gateway(overrides: Partial<FeatureOverridesGateway> = {}): FeatureOverridesGateway {
  return {
    list: vi.fn(),
    update: vi.fn().mockResolvedValue(sampleRow),
    ...overrides
  }
}

describe('updateFeatureOverrideUseCase', () => {
  it('passes through a valid force-disable with a trimmed message', async () => {
    const gw = gateway()
    const update = createUpdateFeatureOverrideUseCase(gw)

    await update('feature:whatsapp', {
      state: 'ForceDisabled',
      maintenanceMessage: '  Vendor outage  '
    })

    expect(gw.update).toHaveBeenCalledWith('feature:whatsapp', {
      state: 'ForceDisabled',
      maintenanceMessage: 'Vendor outage'
    })
  })

  it('passes through a valid force-enable with a null message', async () => {
    const gw = gateway()
    const update = createUpdateFeatureOverrideUseCase(gw)

    await update('feature:analytics', {
      state: 'ForceEnabled',
      maintenanceMessage: null
    })

    expect(gw.update).toHaveBeenCalledWith('feature:analytics', {
      state: 'ForceEnabled',
      maintenanceMessage: null
    })
  })

  it('normalises an empty-string maintenance message to null when not disabling', async () => {
    const gw = gateway()
    const update = createUpdateFeatureOverrideUseCase(gw)

    await update('feature:analytics', {
      state: 'Default',
      maintenanceMessage: '   '
    })

    expect(gw.update).toHaveBeenCalledWith('feature:analytics', {
      state: 'Default',
      maintenanceMessage: null
    })
  })

  it('throws when force-disabling without a message', async () => {
    const gw = gateway()
    const update = createUpdateFeatureOverrideUseCase(gw)

    const input: UpdateFeatureOverrideInput = { state: 'ForceDisabled', maintenanceMessage: '   ' }

    await expect(update('feature:whatsapp', input))
      .rejects.toBeInstanceOf(MissingMaintenanceMessageError)
    expect(gw.update).not.toHaveBeenCalled()
  })

  it('throws when supplying a message with a non-disabled state', async () => {
    const gw = gateway()
    const update = createUpdateFeatureOverrideUseCase(gw)

    const input: UpdateFeatureOverrideInput = {
      state: 'ForceEnabled',
      maintenanceMessage: 'Stale message'
    }

    await expect(update('feature:analytics', input))
      .rejects.toBeInstanceOf(StaleMaintenanceMessageError)
    expect(gw.update).not.toHaveBeenCalled()
  })
})
