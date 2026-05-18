import type { Ref } from 'vue'
import type { SuspendSchoolInput } from '~/features/platform-schools/application/ports'
import { createHttpSchoolsGateway } from '~/features/platform-schools/infrastructure/httpSchoolsGateway'
import { createGetPlatformSchoolUseCase } from '~/features/platform-schools/application/getPlatformSchoolUseCase'
import { createSuspendSchoolUseCase } from '~/features/platform-schools/application/suspendSchoolUseCase'
import { createReactivateSchoolUseCase } from '~/features/platform-schools/application/reactivateSchoolUseCase'

// Single-school view composition root. id is a Ref so the route param can
// drive the fetch reactively when the user navigates between detail pages
// without a full reload.
export function usePlatformSchool(id: Ref<string>) {
  const api = useApi()
  const gateway = createHttpSchoolsGateway(api)
  const get = createGetPlatformSchoolUseCase(gateway)
  const suspend = createSuspendSchoolUseCase(gateway)
  const reactivate = createReactivateSchoolUseCase(gateway)

  const query = useAsyncData(
    () => `platform-school-${id.value}`,
    () => get(id.value),
    { server: false, watch: [id] }
  )

  async function suspendSchool(input: SuspendSchoolInput) {
    await suspend(id.value, input)
    await query.refresh()
  }

  async function reactivateSchool() {
    await reactivate(id.value)
    await query.refresh()
  }

  return {
    ...query,
    suspendSchool,
    reactivateSchool
  }
}
