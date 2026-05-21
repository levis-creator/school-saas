import type { StudentsGateway } from '~/features/students/application/ports'
import type { Student, UpdateStudentInput } from '~/features/students/domain/types'

export type UpdateStudentUseCase = (id: string, input: UpdateStudentInput) => Promise<Student>

// Trims names and collapses a blank middle name to null. Status and xmin pass
// through untouched: the basic-fields edit form carries the student's current
// status forward (status changes are a separate concern) and echoes the xmin
// it read so the backend can reject a stale write with 409.
export function createUpdateStudentUseCase(gateway: StudentsGateway): UpdateStudentUseCase {
  return (id, input) => {
    const middleName = input.middleName?.trim()
    return gateway.updateStudent(id, {
      firstName: input.firstName.trim(),
      lastName: input.lastName.trim(),
      middleName: middleName ? middleName : null,
      dateOfBirth: input.dateOfBirth,
      gender: input.gender,
      status: input.status,
      xmin: input.xmin
    })
  }
}
