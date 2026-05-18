import type { Ref } from 'vue'
import type { CreatePlatformUserInput, ListPlatformUsersParams } from '~/features/platform-users/application/ports'
import { createHttpPlatformUsersGateway } from '~/features/platform-users/infrastructure/httpPlatformUsersGateway'
import { createListPlatformUsersUseCase } from '~/features/platform-users/application/listPlatformUsersUseCase'
import { createCreatePlatformUserUseCase } from '~/features/platform-users/application/createPlatformUserUseCase'
import { createDeactivatePlatformUserUseCase } from '~/features/platform-users/application/deactivatePlatformUserUseCase'

// Composition root for the platform-users feature. Exposes reactive paginated
// list state (via useAsyncData) plus imperative create/deactivate actions that
// refresh the list on success.
export function usePlatformUsers(params?: Ref<ListPlatformUsersParams>) {
  const api = useApi()
  const gateway = createHttpPlatformUsersGateway(api)
  const list = createListPlatformUsersUseCase(gateway)
  const create = createCreatePlatformUserUseCase(gateway)
  const deactivate = createDeactivatePlatformUserUseCase(gateway)

  const safeParams = params ?? ref<ListPlatformUsersParams>({})

  const query = useAsyncData(
    'platform-users',
    () => list(safeParams.value),
    { server: false, watch: [safeParams] }
  )

  async function createOperator(input: CreatePlatformUserInput) {
    const created = await create(input)
    await query.refresh()
    return created
  }

  async function deactivateOperator(id: string) {
    await deactivate(id)
    await query.refresh()
  }

  return {
    ...query,
    createOperator,
    deactivateOperator
  }
}
