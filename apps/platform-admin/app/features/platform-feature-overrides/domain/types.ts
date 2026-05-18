// Mirrors backend Soma.Modules.Platform.Entities.FeatureOverrideState.
// Stored as string in Postgres (HasConversion<string>()) so the wire format
// is the enum name verbatim.
export type FeatureOverrideState = 'Default' | 'ForceDisabled' | 'ForceEnabled'

export const FEATURE_OVERRIDE_STATES: ReadonlyArray<{
  value: FeatureOverrideState
  label: string
  description: string
  color: 'neutral' | 'error' | 'success'
}> = [
  {
    value: 'Default',
    label: 'Default',
    description: 'Feature follows the school’s subscription tier (no override).',
    color: 'neutral'
  },
  {
    value: 'ForceDisabled',
    label: 'Force-disabled',
    description: 'Unavailable for every school even if their tier includes it. Returns 503 with the maintenance message.',
    color: 'error'
  },
  {
    value: 'ForceEnabled',
    label: 'Force-enabled',
    description: 'Granted to every school regardless of tier. Useful for open betas and promotions.',
    color: 'success'
  }
]

// Mirrors backend Soma.Modules.Platform.Dtos.FeatureOverrideDto.
export interface FeatureOverride {
  featureCode: string
  state: FeatureOverrideState
  maintenanceMessage: string | null
  updatedAt: string | null
  updatedBy: string | null
}
