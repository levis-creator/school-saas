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

export interface StudentsGateway {
  // GET /students — paginated, optionally filtered by search + classId.
  listStudents(params: ListStudentsParams): Promise<Paginated<StudentListItem>>
  // GET /students/{id} — full student record.
  getStudent(id: string): Promise<Student>
  // GET /students/classes — read-only class list for the filter/picker.
  listClasses(): Promise<ClassListItem[]>
  // POST /students — create a student, returns the created record.
  createStudent(input: CreateStudentInput): Promise<Student>
  // PATCH /students/{id} — update basic fields, returns the updated record.
  updateStudent(id: string, input: UpdateStudentInput): Promise<Student>
  // POST /students/{id}/transfer — move to a different class.
  transferStudent(id: string, input: TransferStudentInput): Promise<Student>
  // POST /students/{id}/photo (multipart) — set/replace the photo.
  uploadPhoto(id: string, file: File): Promise<Student>
  // DELETE /students/{id}/photo — remove the photo.
  removePhoto(id: string): Promise<Student>
}
