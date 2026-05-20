// Per-school override surface is intentionally narrower than the global one:
// platform admins can disable a feature for a single school but not force-on
// (force-on would bypass the tier's billing, which should go through a tier
// change instead). Default = "no override; inherit global + tier".
export type SchoolFeatureOverrideState = 'Default' | 'ForceDisabled'

export const SCHOOL_FEATURE_OVERRIDE_STATES: ReadonlyArray<{
  value: SchoolFeatureOverrideState
  label: string
  description: string
  color: 'neutral' | 'error'
}> = [
  {
    value: 'Default',
    label: 'Default',
    description: 'No per-school override — inherits the global override and the school’s tier.',
    color: 'neutral'
  },
  {
    value: 'ForceDisabled',
    label: 'Force-disabled',
    description: 'Disable this feature for this school only. The school receives 503 with the maintenance message.',
    color: 'error'
  }
]

// Mirrors backend Soma.Modules.Platform.Dtos.SchoolFeatureOverrideDto. The
// server synthesises a Default row for every feature in SomaFeatureRegistry,
// so the array length always equals the catalog size.
export interface SchoolFeatureOverride {
  featureCode: string
  state: SchoolFeatureOverrideState
  maintenanceMessage: string | null
  updatedAt: string | null
  updatedBy: string | null
}
