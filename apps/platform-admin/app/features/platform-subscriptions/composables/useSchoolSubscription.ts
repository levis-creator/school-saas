import type { Ref } from 'vue'
import { createHttpSubscriptionsGateway } from '~/features/platform-subscriptions/infrastructure/httpSubscriptionsGateway'
import { createGetSchoolSubscriptionUseCase } from '~/features/platform-subscriptions/application/getSchoolSubscriptionUseCase'
import { createChangeTierUseCase } from '~/features/platform-subscriptions/application/changeTierUseCase'
import { createCancelSubscriptionUseCase } from '~/features/platform-subscriptions/application/cancelSubscriptionUseCase'
import type {
  ChangeTierInput,
  ReasonInput
} from '~/features/platform-subscriptions/application/ports'

// Composition root for the school-detail Subscription tab. Wraps the
// /platform/schools/{id}/subscription endpoint and exposes the two mutating
// actions a tab can trigger (change tier, cancel). Suspend/reactivate aren't
// surfaced here — they live on the dedicated /subscriptions page.
export function useSchoolSubscription(schoolId: Ref<string>) {
  const api = useApi()
  const gateway = createHttpSubscriptionsGateway(api)
  const getBundle = createGetSchoolSubscriptionUseCase(gateway)
  const changeTier = createChangeTierUseCase(gateway)
  const cancel = createCancelSubscriptionUseCase(gateway)

  const query = useAsyncData(
    () => `school-subscription:${schoolId.value}`,
    () => getBundle(schoolId.value),
    { server: false, watch: [schoolId] }
  )

  async function changeSubscriptionTier(id: string, input: ChangeTierInput) {
    const result = await changeTier(id, input)
    await query.refresh()
    return result
  }

  async function cancelSubscription(id: string, input: ReasonInput) {
    await cancel(id, input)
    await query.refresh()
  }

  return {
    ...query,
    changeSubscriptionTier,
    cancelSubscription
  }
}
