import { createHttpGuardiansGateway } from '~/features/students/infrastructure/httpGuardiansGateway'
import { createCreateGuardianUseCase } from '~/features/students/application/createGuardianUseCase'
import { createUpdateGuardianUseCase } from '~/features/students/application/updateGuardianUseCase'
import type {
  CreateGuardianInput,
  LinkGuardianInput,
  UpdateGuardianInput
} from '~/features/students/domain/guardian'

// Composition root for the guardian write-path + the link picker's search.
// Pages/components own their own submitting/error state (LoginCard pattern).
export function useGuardianMutations() {
  const gateway = createHttpGuardiansGateway(useApi())
  const createGuardian = createCreateGuardianUseCase(gateway)
  const updateGuardian = createUpdateGuardianUseCase(gateway)

  return {
    create: (studentId: string, input: CreateGuardianInput) => createGuardian(studentId, input),
    update: (studentId: string, guardianId: string, input: UpdateGuardianInput) =>
      updateGuardian(studentId, guardianId, input),
    linkExisting: (studentId: string, input: LinkGuardianInput) => gateway.linkExisting(studentId, input),
    unlink: (studentId: string, guardianId: string) => gateway.unlink(studentId, guardianId),
    search: (query: string) => gateway.search(query)
  }
}
