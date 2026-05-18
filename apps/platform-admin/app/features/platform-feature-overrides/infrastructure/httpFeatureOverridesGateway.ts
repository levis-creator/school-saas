import type { ApiClient } from '~/core/http/types'
import type { FeatureOverride } from '~/features/platform-feature-overrides/domain/types'
import type { FeatureOverridesGateway, UpdateFeatureOverrideInput } from '~/features/platform-feature-overrides/application/ports'

export function createHttpFeatureOverridesGateway(api: ApiClient): FeatureOverridesGateway {
  return {
    async list() {
      return await api<FeatureOverride[]>('/platform/feature-overrides')
    },
    async update(featureCode: string, input: UpdateFeatureOverrideInput) {
      return await api<FeatureOverride>(
        `/platform/feature-overrides/${encodeURIComponent(featureCode)}`,
        { method: 'PUT', body: input }
      )
    }
  }
}
