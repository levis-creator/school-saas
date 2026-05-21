import type { StudentsGateway } from '~/features/students/application/ports'
import type { CreateStudentInput, Student } from '~/features/students/domain/types'

export type CreateStudentUseCase = (input: CreateStudentInput) => Promise<Student>

// Normalises raw form values before they hit the API:
//   - admission number trimmed + upper-cased to match the backend's
//     ^[A-Z0-9/\-]{3,50}$ rule (operators commonly type lower-case),
//   - names trimmed,
//   - blank middle name / class id collapsed to null so they don't round-trip
//     as empty strings.
export function createCreateStudentUseCase(gateway: StudentsGateway): CreateStudentUseCase {
  return (input) => {
    const middleName = input.middleName?.trim()
    return gateway.createStudent({
      admissionNumber: input.admissionNumber.trim().toUpperCase(),
      firstName: input.firstName.trim(),
      lastName: input.lastName.trim(),
      middleName: middleName ? middleName : null,
      dateOfBirth: input.dateOfBirth,
      gender: input.gender,
      currentClassId: input.currentClassId ? input.currentClassId : null
    })
  }
}
