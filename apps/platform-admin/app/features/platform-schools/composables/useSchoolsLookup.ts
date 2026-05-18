import { createHttpSchoolsGateway } from '~/features/platform-schools/infrastructure/httpSchoolsGateway'
import { createListSchoolsUseCase } from '~/features/platform-schools/application/listSchoolsUseCase'
import type { PlatformSchool } from '~/features/platform-schools/domain/types'

// Imperative lookup used by searchable selects (audit filter, etc.). Caps
// each query at 20 results — the dropdown is for narrowing, not paging.
//
// Returns the bound use case directly so callers can debounce / cache however
// they like.
export function useSchoolsLookup() {
  const api = useApi()
  const gateway = createHttpSchoolsGateway(api)
  const listSchools = createListSchoolsUseCase(gateway)
  return async (search: string): Promise<PlatformSchool[]> => {
    return await listSchools({
      page: 1,
      pageSize: 20,
      search: search.trim() || undefined
    })
  }
}
