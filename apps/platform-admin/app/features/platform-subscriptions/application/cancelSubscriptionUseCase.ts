import type { ReasonInput, SubscriptionsGateway } from '~/features/platform-subscriptions/application/ports'
import { MissingCancelReasonError } from '~/features/platform-subscriptions/domain/errors'

export type CancelSubscriptionUseCase = (id: string, input: ReasonInput) => Promise<void>

export function createCancelSubscriptionUseCase(gateway: SubscriptionsGateway): CancelSubscriptionUseCase {
  return async (id, input) => {
    if (!input.reason || input.reason.trim().length === 0) {
      throw new MissingCancelReasonError()
    }
    await gateway.cancel(id, { reason: input.reason.trim() })
  }
}
