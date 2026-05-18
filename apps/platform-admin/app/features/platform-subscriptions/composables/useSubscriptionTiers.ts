import { createHttpSubscriptionsGateway } from '~/features/platform-subscriptions/infrastructure/httpSubscriptionsGateway'
import { createListTiersUseCase } from '~/features/platform-subscriptions/application/listTiersUseCase'

// Tier catalog is small and changes rarely — single useAsyncData load on
// dialog open is fine. Callers typically filter to `isActive` themselves.
export function useSubscriptionTiers() {
  const api = useApi()
  const gateway = createHttpSubscriptionsGateway(api)
  const listTiers = createListTiersUseCase(gateway)

  return useAsyncData(
    'platform-subscription-tiers',
    () => listTiers(),
    { server: false }
  )
}
