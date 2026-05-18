import { createHttpSchoolsGateway } from '~/features/platform-schools/infrastructure/httpSchoolsGateway'
import { createListSchoolsUseCase } from '~/features/platform-schools/application/listSchoolsUseCase'

// Dashboard widget: latest N schools. Composition root wires the authed HTTP
// client → gateway → use case, then returns useAsyncData's reactive payload.
//
// Backend ordering is whatever PlatformSchoolsService chooses (typically
// CreatedAt DESC for a /platform/schools listing); we don't re-sort client-side.
export function useRecentSchools(limit = 5) {
  const api = useApi()
  const gateway = createHttpSchoolsGateway(api)
  const listSchools = createListSchoolsUseCase(gateway)

  return useAsyncData(
    `platform-schools-recent-${limit}`,
    () => listSchools({ page: 1, pageSize: limit }),
    { server: false }
  )
}
