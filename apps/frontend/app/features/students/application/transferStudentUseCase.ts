import type { StudentsGateway } from '~/features/students/application/ports'
import type { Student, TransferStudentInput } from '~/features/students/domain/types'

export type TransferStudentUseCase = (id: string, input: TransferStudentInput) => Promise<Student>

// Guards against an empty target before hitting the API (the modal disables the
// confirm button until a class is chosen, but a stale call shouldn't round-trip
// an empty class id). xmin passes through for optimistic concurrency.
export function createTransferStudentUseCase(gateway: StudentsGateway): TransferStudentUseCase {
  return async (id, input) => {
    const targetClassId = input.targetClassId?.trim()
    if (!targetClassId) {
      throw new Error('Select a class to transfer the student to.')
    }
    return await gateway.transferStudent(id, { targetClassId, xmin: input.xmin })
  }
}
