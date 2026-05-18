import type { Ref } from 'vue'
import type { CreateTierInput, UpdateTierInput } from '~/features/platform-tiers/domain/types'
import type { ListTiersParams } from '~/features/platform-tiers/application/ports'
import { createHttpTiersGateway } from '~/features/platform-tiers/infrastructure/httpTiersGateway'
import { createListTiersUseCase } from '~/features/platform-tiers/application/listTiersUseCase'
import { createCreateTierUseCase } from '~/features/platform-tiers/application/createTierUseCase'
import { createUpdateTierUseCase } from '~/features/platform-tiers/application/updateTierUseCase'
import { createSetTierActiveUseCase } from '~/features/platform-tiers/application/setTierActiveUseCase'

export function usePlatformTiers(params?: Ref<ListTiersParams>) {
  const api = useApi()
  const gateway = createHttpTiersGateway(api)
  const list = createListTiersUseCase(gateway)
  const createOne = createCreateTierUseCase(gateway)
  const updateOne = createUpdateTierUseCase(gateway)
  const setActive = createSetTierActiveUseCase(gateway)

  const safeParams = params ?? ref<ListTiersParams>({ includeInactive: true })

  const query = useAsyncData(
    'platform-tiers',
    () => list(safeParams.value),
    { server: false, watch: [safeParams] }
  )

  async function createTier(input: CreateTierInput) {
    const created = await createOne(input)
    await query.refresh()
    return created
  }

  async function updateTier(id: string, input: UpdateTierInput) {
    const updated = await updateOne(id, input)
    await query.refresh()
    return updated
  }

  async function setTierActive(id: string, active: boolean) {
    const result = await setActive(id, active)
    await query.refresh()
    return result
  }

  return {
    ...query,
    createTier,
    updateTier,
    setTierActive
  }
}
