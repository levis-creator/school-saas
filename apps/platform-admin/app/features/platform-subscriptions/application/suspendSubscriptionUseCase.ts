import type { ReasonInput, SubscriptionsGateway } from '~/features/platform-subscriptions/application/ports'
import { MissingSuspendReasonError } from '~/features/platform-subscriptions/domain/errors'

export type SuspendSubscriptionUseCase = (id: string, input: ReasonInput) => Promise<void>

export function createSuspendSubscriptionUseCase(gateway: SubscriptionsGateway): SuspendSubscriptionUseCase {
  return async (id, input) => {
    if (!input.reason || input.reason.trim().length === 0) {
      throw new MissingSuspendReasonError()
    }
    await gateway.suspend(id, { reason: input.reason.trim() })
  }
}
