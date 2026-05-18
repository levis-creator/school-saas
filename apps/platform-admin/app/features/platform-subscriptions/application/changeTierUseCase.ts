import type { PlatformSubscription } from '~/features/platform-subscriptions/domain/types'
import type { ChangeTierInput, SubscriptionsGateway } from '~/features/platform-subscriptions/application/ports'
import { SubscriptionRequiresTierError } from '~/features/platform-subscriptions/domain/errors'

export type ChangeTierUseCase = (id: string, input: ChangeTierInput) => Promise<PlatformSubscription>

export function createChangeTierUseCase(gateway: SubscriptionsGateway): ChangeTierUseCase {
  return async (id, input) => {
    if (!input.tierSlug || input.tierSlug.trim().length === 0) {
      throw new SubscriptionRequiresTierError()
    }
    return await gateway.changeTier(id, { tierSlug: input.tierSlug.trim() })
  }
}
