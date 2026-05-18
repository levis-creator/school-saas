import type { FeatureOverride, FeatureOverrideState } from '~/features/platform-feature-overrides/domain/types'

export interface UpdateFeatureOverrideInput {
  state: FeatureOverrideState
  maintenanceMessage: string | null
}

export interface FeatureOverridesGateway {
  list(): Promise<FeatureOverride[]>
  update(featureCode: string, input: UpdateFeatureOverrideInput): Promise<FeatureOverride>
}
