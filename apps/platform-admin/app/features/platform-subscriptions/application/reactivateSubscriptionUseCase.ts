import type { SubscriptionsGateway } from '~/features/platform-subscriptions/application/ports'

export type ReactivateSubscriptionUseCase = (id: string) => Promise<void>

export function createReactivateSubscriptionUseCase(gateway: SubscriptionsGateway): ReactivateSubscriptionUseCase {
  return id => gateway.reactivate(id)
}
