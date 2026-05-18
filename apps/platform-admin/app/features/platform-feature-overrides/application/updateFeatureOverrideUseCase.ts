import type { FeatureOverride } from '~/features/platform-feature-overrides/domain/types'
import type { FeatureOverridesGateway, UpdateFeatureOverrideInput } from '~/features/platform-feature-overrides/application/ports'
import { MissingMaintenanceMessageError, StaleMaintenanceMessageError } from '~/features/platform-feature-overrides/domain/errors'

export type UpdateFeatureOverrideUseCase = (
  featureCode: string,
  input: UpdateFeatureOverrideInput
) => Promise<FeatureOverride>

// Mirrors backend UpdateFeatureOverrideDtoValidator: maintenance message is
// required when force-disabling, forbidden otherwise. Trimming + null-coercion
// happens here so the wire payload matches what the server stores (e.g. an
// all-whitespace string never makes it past the gateway).
export function createUpdateFeatureOverrideUseCase(
  gateway: FeatureOverridesGateway
): UpdateFeatureOverrideUseCase {
  return async (featureCode, input) => {
    const trimmed = input.maintenanceMessage?.trim() ?? null
    const normalised = trimmed && trimmed.length > 0 ? trimmed : null

    if (input.state === 'ForceDisabled' && normalised === null) {
      throw new MissingMaintenanceMessageError()
    }
    if (input.state !== 'ForceDisabled' && normalised !== null) {
      throw new StaleMaintenanceMessageError()
    }

    return await gateway.update(featureCode, {
      state: input.state,
      maintenanceMessage: normalised
    })
  }
}
