import type { PlatformSubscription } from '~/features/platform-subscriptions/domain/types'
import type { ListSubscriptionsParams, SubscriptionsGateway } from '~/features/platform-subscriptions/application/ports'

export type ListSubscriptionsUseCase = (params?: ListSubscriptionsParams) => Promise<PlatformSubscription[]>

export function createListSubscriptionsUseCase(gateway: SubscriptionsGateway): ListSubscriptionsUseCase {
  return (params = {}) => gateway.list(params)
}
