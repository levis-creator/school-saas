import type { ApiClient } from '~/core/http/types'
import type { StudentsGateway } from '~/features/students/application/ports'
import type {
  ClassListItem,
  CreateStudentInput,
  ListStudentsParams,
  Paginated,
  Student,
  StudentListItem,
  TransferStudentInput,
  UpdateStudentInput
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
    },
    async createStudent(input: CreateStudentInput) {
      return await api<Student>('/students', { method: 'POST', body: input })
    },
    async updateStudent(id: string, input: UpdateStudentInput) {
      return await api<Student>(`/students/${id}`, { method: 'PATCH', body: input })
    },
    async transferStudent(id: string, input: TransferStudentInput) {
      return await api<Student>(`/students/${id}/transfer`, { method: 'POST', body: input })
    }
  }
}
