import type { SchoolFeatureOverride } from '~/features/platform-school-feature-overrides/domain/types'
import type { SchoolFeatureOverridesGateway } from '~/features/platform-school-feature-overrides/application/ports'

export type ListSchoolFeatureOverridesUseCase = (schoolId: string) => Promise<SchoolFeatureOverride[]>

export function createListSchoolFeatureOverridesUseCase(
  gateway: SchoolFeatureOverridesGateway
): ListSchoolFeatureOverridesUseCase {
  return schoolId => gateway.list(schoolId)
}
