import type { FeatureOverride } from '~/features/platform-feature-overrides/domain/types'
import type { UpdateFeatureOverrideInput } from '~/features/platform-feature-overrides/application/ports'
import { createHttpFeatureOverridesGateway } from '~/features/platform-feature-overrides/infrastructure/httpFeatureOverridesGateway'
import { createListFeatureOverridesUseCase } from '~/features/platform-feature-overrides/application/listFeatureOverridesUseCase'
import { createUpdateFeatureOverrideUseCase } from '~/features/platform-feature-overrides/application/updateFeatureOverrideUseCase'

export function usePlatformFeatureOverrides() {
  const api = useApi()
  const gateway = createHttpFeatureOverridesGateway(api)
  const list = createListFeatureOverridesUseCase(gateway)
  const updateOne = createUpdateFeatureOverrideUseCase(gateway)

  const query = useAsyncData(
    'platform-feature-overrides',
    () => list(),
    { server: false }
  )

  async function updateFeatureOverride(featureCode: string, input: UpdateFeatureOverrideInput) {
    const updated = await updateOne(featureCode, input)
    if (query.data.value) {
      // Optimistic local update — avoid a full refresh round-trip when the
      // server confirms the change, but stay correct if the row vanished
      // between list() and update() (returned row simply isn't merged).
      const next = query.data.value.map((row: FeatureOverride) =>
        row.featureCode === featureCode ? updated : row
      )
      query.data.value = next
    }
    return updated
  }

  return {
    ...query,
    updateFeatureOverride
  }
}
