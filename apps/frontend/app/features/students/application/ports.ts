import type {
  ClassListItem,
  ListStudentsParams,
  Paginated,
  Student,
  StudentListItem
} from '~/features/students/domain/types'

export interface StudentsGateway {
  // GET /students — paginated, optionally filtered by search + classId.
  listStudents(params: ListStudentsParams): Promise<Paginated<StudentListItem>>
  // GET /students/{id} — full student record.
  getStudent(id: string): Promise<Student>
  // GET /students/classes — read-only class list for the filter/picker.
  listClasses(): Promise<ClassListItem[]>
}
