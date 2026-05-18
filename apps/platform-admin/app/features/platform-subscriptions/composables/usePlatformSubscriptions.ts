import type { Ref } from 'vue'
import type {
  ChangeTierInput,
  CreateSubscriptionInput,
  ListSubscriptionsParams,
  ReasonInput
} from '~/features/platform-subscriptions/application/ports'
import { createHttpSubscriptionsGateway } from '~/features/platform-subscriptions/infrastructure/httpSubscriptionsGateway'
import { createListSubscriptionsUseCase } from '~/features/platform-subscriptions/application/listSubscriptionsUseCase'
import { createCreateSubscriptionUseCase } from '~/features/platform-subscriptions/application/createSubscriptionUseCase'
import { createChangeTierUseCase } from '~/features/platform-subscriptions/application/changeTierUseCase'
import { createSuspendSubscriptionUseCase } from '~/features/platform-subscriptions/application/suspendSubscriptionUseCase'
import { createReactivateSubscriptionUseCase } from '~/features/platform-subscriptions/application/reactivateSubscriptionUseCase'
import { createCancelSubscriptionUseCase } from '~/features/platform-subscriptions/application/cancelSubscriptionUseCase'

// Composition root for the subscriptions admin view. Mirrors usePlatformSchools:
// reactive list state + imperative mutations that refresh the list on success.
//
// Backend returns a flat array (no pagination envelope), so we derive
// "more results may exist" from `rows.length === pageSize`.
export function usePlatformSubscriptions(params?: Ref<ListSubscriptionsParams>) {
  const api = useApi()
  const gateway = createHttpSubscriptionsGateway(api)
  const list = createListSubscriptionsUseCase(gateway)
  const create = createCreateSubscriptionUseCase(gateway)
  const changeTier = createChangeTierUseCase(gateway)
  const suspend = createSuspendSubscriptionUseCase(gateway)
  const reactivate = createReactivateSubscriptionUseCase(gateway)
  const cancel = createCancelSubscriptionUseCase(gateway)

  const safeParams = params ?? ref<ListSubscriptionsParams>({})

  const query = useAsyncData(
    'platform-subscriptions',
    () => list(safeParams.value),
    { server: false, watch: [safeParams] }
  )

  async function createSubscription(input: CreateSubscriptionInput) {
    const created = await create(input)
    await query.refresh()
    return created
  }

  async function changeSubscriptionTier(id: string, input: ChangeTierInput) {
    const updated = await changeTier(id, input)
    await query.refresh()
    return updated
  }

  async function suspendSubscription(id: string, input: ReasonInput) {
    await suspend(id, input)
    await query.refresh()
  }

  async function reactivateSubscription(id: string) {
    await reactivate(id)
    await query.refresh()
  }

  async function cancelSubscription(id: string, input: ReasonInput) {
    await cancel(id, input)
    await query.refresh()
  }

  return {
    ...query,
    createSubscription,
    changeSubscriptionTier,
    suspendSubscription,
    reactivateSubscription,
    cancelSubscription
  }
}
