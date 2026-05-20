import type { SchoolFeatureOverride, SchoolFeatureOverrideState } from '~/features/platform-school-feature-overrides/domain/types'

export interface UpsertSchoolFeatureOverrideInput {
  state: SchoolFeatureOverrideState
  maintenanceMessage: string | null
}

export interface SchoolFeatureOverridesGateway {
  list(schoolId: string): Promise<SchoolFeatureOverride[]>
  upsert(
    schoolId: string,
    featureCode: string,
    input: UpsertSchoolFeatureOverrideInput
  ): Promise<SchoolFeatureOverride>
}
