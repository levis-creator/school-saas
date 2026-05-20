import type { ApiClient } from '~/core/http/types'
import type { SchoolFeatureOverride } from '~/features/platform-school-feature-overrides/domain/types'
import type { SchoolFeatureOverridesGateway, UpsertSchoolFeatureOverrideInput } from '~/features/platform-school-feature-overrides/application/ports'

export function createHttpSchoolFeatureOverridesGateway(api: ApiClient): SchoolFeatureOverridesGateway {
  return {
    async list(schoolId: string) {
      return await api<SchoolFeatureOverride[]>(
        `/platform/schools/${encodeURIComponent(schoolId)}/feature-overrides`
      )
    },
    async upsert(schoolId: string, featureCode: string, input: UpsertSchoolFeatureOverrideInput) {
      return await api<SchoolFeatureOverride>(
        `/platform/schools/${encodeURIComponent(schoolId)}/feature-overrides/${encodeURIComponent(featureCode)}`,
        { method: 'PUT', body: input }
      )
    }
  }
}
