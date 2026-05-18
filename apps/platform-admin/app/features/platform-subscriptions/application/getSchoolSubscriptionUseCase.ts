import type { SubscriptionsGateway } from '~/features/platform-subscriptions/application/ports'
import type { SchoolSubscriptionBundle } from '~/features/platform-subscriptions/domain/types'

export type GetSchoolSubscriptionUseCase = (schoolId: string) => Promise<SchoolSubscriptionBundle>

export function createGetSchoolSubscriptionUseCase(
  gateway: SubscriptionsGateway
): GetSchoolSubscriptionUseCase {
  return (schoolId) => gateway.getForSchool(schoolId)
}
