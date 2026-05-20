import type { ApiClient } from '~/core/http/types'
import type { StudentsGateway } from '~/features/students/application/ports'
import type {
  ClassListItem,
  ListStudentsParams,
  Paginated,
  Student,
  StudentListItem
} from '~/features/students/domain/types'

export function createHttpStudentsGateway(api: ApiClient): StudentsGateway {
  return {
    async listStudents(params: ListStudentsParams) {
      return await api<Paginated<StudentListItem>>('/students', {
        query: {
          page: params.page,
          pageSize: params.pageSize,
          // ofetch drops undefined query keys, so optional filters fall away
          // cleanly when not set.
          search: params.search,
          classId: params.classId ?? undefined
        }
      })
    },
    async getStudent(id: string) {
      return await api<Student>(`/students/${id}`)
    },
    async listClasses() {
      return await api<ClassListItem[]>('/students/classes')
    }
  }
}
