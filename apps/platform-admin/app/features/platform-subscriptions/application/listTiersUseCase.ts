import type { SubscriptionTier } from '~/features/platform-subscriptions/domain/types'
import type { SubscriptionsGateway } from '~/features/platform-subscriptions/application/ports'

export type ListTiersUseCase = () => Promise<SubscriptionTier[]>

export function createListTiersUseCase(gateway: SubscriptionsGateway): ListTiersUseCase {
  return () => gateway.listTiers()
}
