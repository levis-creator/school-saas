import type { GuardiansGateway } from '~/features/students/application/guardianPorts'
import type { CreateGuardianInput, Guardian } from '~/features/students/domain/guardian'

export type CreateGuardianUseCase = (studentId: string, input: CreateGuardianInput) => Promise<Guardian>

// Trims names/phone and collapses blank optional fields to null before hitting
// the API (the backend validates shape; this just normalises whitespace).
export function createCreateGuardianUseCase(gateway: GuardiansGateway): CreateGuardianUseCase {
  return async (studentId, input) => {
    return await gateway.create(studentId, normalize(input))
  }
}

export function normalize(input: CreateGuardianInput): CreateGuardianInput {
  const email = input.email?.trim()
  const relationship = input.relationship?.trim()
  return {
    firstName: input.firstName.trim(),
    lastName: input.lastName.trim(),
    phone: input.phone.trim(),
    email: email ? email : null,
    relationship: relationship ? relationship : null,
    isPrimaryContact: input.isPrimaryContact
  }
}
