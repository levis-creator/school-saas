import type { StudentsGateway } from '~/features/students/application/ports'
import type { Student, StudentStatus } from '~/features/students/domain/types'

export type ChangeStatusUseCase = (student: Student, status: StudentStatus) => Promise<Student>

// Status changes go through PATCH /students/{id} (UpdateStudentDto carries the
// status), so we resend the student's current basic fields unchanged alongside
// the new status + its xmin. Rejects a no-op so we don't waste a round trip or
// bump the version for nothing.
export function createChangeStatusUseCase(gateway: StudentsGateway): ChangeStatusUseCase {
  return async (student, status) => {
    if (status === student.status) {
      throw new Error('Student already has that status.')
    }
    return await gateway.updateStudent(student.id, {
      firstName: student.firstName,
      lastName: student.lastName,
      middleName: student.middleName,
      dateOfBirth: student.dateOfBirth,
      gender: student.gender,
      status,
      xmin: student.xmin
    })
  }
}
