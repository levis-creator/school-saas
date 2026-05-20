import type { SchoolSession } from '~/features/auth/domain/types'
import type { SessionGateway } from '~/features/auth/application/ports'

export type GetSchoolSessionUseCase = () => Promise<SchoolSession | null>

// Single-call read-through. No client-side caching here; the composable wraps
// this with useAsyncData when reactivity is needed.
export function createGetSchoolSessionUseCase(gateway: SessionGateway): GetSchoolSessionUseCase {
  return () => gateway.get()
}
