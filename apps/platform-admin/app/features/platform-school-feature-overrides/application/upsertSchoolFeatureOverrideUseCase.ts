import type { SchoolFeatureOverride } from '~/features/platform-school-feature-overrides/domain/types'
import type { SchoolFeatureOverridesGateway, UpsertSchoolFeatureOverrideInput } from '~/features/platform-school-feature-overrides/application/ports'
import { MissingMaintenanceMessageError, StaleMaintenanceMessageError } from '~/features/platform-school-feature-overrides/domain/errors'

export type UpsertSchoolFeatureOverrideUseCase = (
  schoolId: string,
  featureCode: string,
  input: UpsertSchoolFeatureOverrideInput
) => Promise<SchoolFeatureOverride>

// Mirrors backend UpsertSchoolFeatureOverrideDtoValidator: maintenance message
// is required when force-disabling, forbidden otherwise. We trim and coerce
// here so an all-whitespace string never makes it past the gateway.
export function createUpsertSchoolFeatureOverrideUseCase(
  gateway: SchoolFeatureOverridesGateway
): UpsertSchoolFeatureOverrideUseCase {
  return async (schoolId, featureCode, input) => {
    const trimmed = input.maintenanceMessage?.trim() ?? null
    const normalised = trimmed && trimmed.length > 0 ? trimmed : null

    if (input.state === 'ForceDisabled' && normalised === null) {
      throw new MissingMaintenanceMessageError()
    }
    if (input.state !== 'ForceDisabled' && normalised !== null) {
      throw new StaleMaintenanceMessageError()
    }

    return await gateway.upsert(schoolId, featureCode, {
      state: input.state,
      maintenanceMessage: normalised
    })
  }
}
