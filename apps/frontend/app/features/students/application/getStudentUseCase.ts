import type { StudentsGateway } from '~/features/students/application/ports'
import type { Student } from '~/features/students/domain/types'

export type GetStudentUseCase = (id: string) => Promise<Student>

export function createGetStudentUseCase(gateway: StudentsGateway): GetStudentUseCase {
  return id => gateway.getStudent(id)
}
