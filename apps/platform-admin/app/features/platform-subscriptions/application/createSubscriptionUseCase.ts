import type { PlatformSubscription } from '~/features/platform-subscriptions/domain/types'
import type { CreateSubscriptionInput, SubscriptionsGateway } from '~/features/platform-subscriptions/application/ports'
import {
  SubscriptionRequiresSchoolError,
  SubscriptionRequiresTierError
} from '~/features/platform-subscriptions/domain/errors'

export type CreateSubscriptionUseCase = (input: CreateSubscriptionInput) => Promise<PlatformSubscription>

// Front-loaded validation mirrors what the backend's
// CreateSubscriptionDtoValidator enforces. Saves the user a 400 round trip
// when the form is obviously incomplete.
export function createCreateSubscriptionUseCase(gateway: SubscriptionsGateway): CreateSubscriptionUseCase {
  return async (input) => {
    if (!input.schoolId) {
      throw new SubscriptionRequiresSchoolError()
    }
    if (!input.tierSlug || input.tierSlug.trim().length === 0) {
      throw new SubscriptionRequiresTierError()
    }
    return await gateway.create({
      schoolId: input.schoolId,
      tierSlug: input.tierSlug.trim(),
      status: input.status,
      periodDays: input.periodDays ?? null
    })
  }
}
