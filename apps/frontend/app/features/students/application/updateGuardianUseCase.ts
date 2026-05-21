import type { GuardiansGateway } from '~/features/students/application/guardianPorts'
import { normalize } from '~/features/students/application/createGuardianUseCase'
import type { Guardian, UpdateGuardianInput } from '~/features/students/domain/guardian'

export type UpdateGuardianUseCase = (
  studentId: string,
  guardianId: string,
  input: UpdateGuardianInput
) => Promise<Guardian>

// Same normalisation as create, carrying the xmin concurrency token through.
export function createUpdateGuardianUseCase(gateway: GuardiansGateway): UpdateGuardianUseCase {
  return async (studentId, guardianId, input) => {
    return await gateway.update(studentId, guardianId, {
      ...normalize(input),
      xmin: input.xmin
    })
  }
}
