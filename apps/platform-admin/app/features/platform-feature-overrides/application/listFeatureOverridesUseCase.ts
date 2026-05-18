import type { FeatureOverride } from '~/features/platform-feature-overrides/domain/types'
import type { FeatureOverridesGateway } from '~/features/platform-feature-overrides/application/ports'

export type ListFeatureOverridesUseCase = () => Promise<FeatureOverride[]>

export function createListFeatureOverridesUseCase(gateway: FeatureOverridesGateway): ListFeatureOverridesUseCase {
  return () => gateway.list()
}
