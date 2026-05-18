import type { Ref } from 'vue'
import type { ListSchoolsParams, SuspendSchoolInput } from '~/features/platform-schools/application/ports'
import { createHttpSchoolsGateway } from '~/features/platform-schools/infrastructure/httpSchoolsGateway'
import { createListSchoolsUseCase } from '~/features/platform-schools/application/listSchoolsUseCase'
import { createSuspendSchoolUseCase } from '~/features/platform-schools/application/suspendSchoolUseCase'
import { createReactivateSchoolUseCase } from '~/features/platform-schools/application/reactivateSchoolUseCase'

// Composition root for the list/admin view. Exposes reactive list state plus
// imperative suspend/reactivate that refresh the list on success.
//
// Backend returns a flat array — there's no total/page metadata — so we
// derive "more results may exist" from `rows.length === pageSize`.
export function usePlatformSchools(params?: Ref<ListSchoolsParams>) {
  const api = useApi()
  const gateway = createHttpSchoolsGateway(api)
  const list = createListSchoolsUseCase(gateway)
  const suspend = createSuspendSchoolUseCase(gateway)
  const reactivate = createReactivateSchoolUseCase(gateway)

  const safeParams = params ?? ref<ListSchoolsParams>({})

  const query = useAsyncData(
    'platform-schools',
    () => list(safeParams.value),
    { server: false, watch: [safeParams] }
  )

  async function suspendSchool(id: string, input: SuspendSchoolInput) {
    await suspend(id, input)
    await query.refresh()
  }

  async function reactivateSchool(id: string) {
    await reactivate(id)
    await query.refresh()
  }

  return {
    ...query,
    suspendSchool,
    reactivateSchool
  }
}
