import type { MaybeRefOrGetter } from 'vue'
import type { SchoolFeatureOverride } from '~/features/platform-school-feature-overrides/domain/types'
import type { UpsertSchoolFeatureOverrideInput } from '~/features/platform-school-feature-overrides/application/ports'
import { createHttpSchoolFeatureOverridesGateway } from '~/features/platform-school-feature-overrides/infrastructure/httpSchoolFeatureOverridesGateway'
import { createListSchoolFeatureOverridesUseCase } from '~/features/platform-school-feature-overrides/application/listSchoolFeatureOverridesUseCase'
import { createUpsertSchoolFeatureOverrideUseCase } from '~/features/platform-school-feature-overrides/application/upsertSchoolFeatureOverrideUseCase'

export function useSchoolFeatureOverrides(schoolId: MaybeRefOrGetter<string>) {
  const api = useApi()
  const gateway = createHttpSchoolFeatureOverridesGateway(api)
  const list = createListSchoolFeatureOverridesUseCase(gateway)
  const upsertOne = createUpsertSchoolFeatureOverrideUseCase(gateway)

  const id = computed(() => toValue(schoolId))

  const query = useAsyncData(
    () => `platform-school-feature-overrides:${id.value}`,
    () => list(id.value),
    { server: false, watch: [id] }
  )

  async function upsertSchoolFeatureOverride(
    featureCode: string,
    input: UpsertSchoolFeatureOverrideInput
  ) {
    const updated = await upsertOne(id.value, featureCode, input)
    if (query.data.value) {
      // Optimistic local update — avoid a full refresh round-trip when the
      // server confirms the change, but stay correct if the row vanished
      // between list() and upsert().
      const next = query.data.value.map((row: SchoolFeatureOverride) =>
        row.featureCode === featureCode ? updated : row
      )
      query.data.value = next
    }
    return updated
  }

  return {
    ...query,
    upsertSchoolFeatureOverride
  }
}
