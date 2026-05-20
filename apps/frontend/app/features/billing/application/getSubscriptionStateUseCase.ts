import type { BillingGateway } from '~/features/billing/application/ports'
import type { SubscriptionState } from '~/features/billing/domain/types'

export type GetSubscriptionStateUseCase = () => Promise<SubscriptionState>

export function createGetSubscriptionStateUseCase(
  gateway: BillingGateway
): GetSubscriptionStateUseCase {
  return () => gateway.getSubscription()
}
