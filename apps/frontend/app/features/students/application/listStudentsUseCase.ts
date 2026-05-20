import type { StudentsGateway } from '~/features/students/application/ports'
import type { ListStudentsParams, Paginated, StudentListItem } from '~/features/students/domain/types'

export type ListStudentsUseCase = (params: ListStudentsParams) => Promise<Paginated<StudentListItem>>

// Normalises the raw UI state into a clean query before hitting the gateway:
//   - page floored to 1 (the backend clamps too, but a 0/negative page from a
//     stale URL shouldn't round-trip),
//   - pageSize clamped to the backend's [1, 200] window,
//   - blank search and empty classId dropped so they don't become `?search=`
//     noise on the request.
const MAX_PAGE_SIZE = 200

export function createListStudentsUseCase(gateway: StudentsGateway): ListStudentsUseCase {
  return (params) => {
    const search = params.search?.trim()
    return gateway.listStudents({
      page: Math.max(1, Math.floor(params.page) || 1),
      pageSize: Math.min(MAX_PAGE_SIZE, Math.max(1, Math.floor(params.pageSize) || 1)),
      search: search ? search : undefined,
      classId: params.classId ? params.classId : undefined
    })
  }
}
