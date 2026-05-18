import type { SchoolsGateway, SuspendSchoolInput } from '~/features/platform-schools/application/ports'
import { MissingSuspendReasonError } from '~/features/platform-schools/domain/errors'

export type SuspendSchoolUseCase = (id: string, input: SuspendSchoolInput) => Promise<void>

// Reason is mandatory; the backend throws `missing_reason` on empty. Failing
// fast in the use case keeps callers from sending a doomed POST.
export function createSuspendSchoolUseCase(gateway: SchoolsGateway): SuspendSchoolUseCase {
  return async (id, input) => {
    if (!input.reason || input.reason.trim().length === 0) {
      throw new MissingSuspendReasonError()
    }
    await gateway.suspend(id, { reason: input.reason.trim() })
  }
}
