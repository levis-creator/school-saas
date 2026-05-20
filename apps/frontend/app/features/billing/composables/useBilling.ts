import { createHttpBillingGateway } from '~/features/billing/infrastructure/httpBillingGateway'
import { createGetSubscriptionStateUseCase } from '~/features/billing/application/getSubscriptionStateUseCase'
import { createListPublicTiersUseCase } from '~/features/billing/application/listPublicTiersUseCase'
import { createChangeTierUseCase } from '~/features/billing/application/changeTierUseCase'
import type { ChangeTierInput } from '~/features/billing/domain/types'

// Composition root for the /billing/upgrade page. Fetches the current
// subscription + the public tier catalog in parallel, exposes a change-tier
// action that refreshes the subscription on success.
export function useBilling() {
  const api = useApi()
  const gateway = createHttpBillingGateway(api)
  const getState = createGetSubscriptionStateUseCase(gateway)
  const listTiers = createListPublicTiersUseCase(gateway)
  const changeTier = createChangeTierUseCase(gateway)

  const subscription = useAsyncData('billing-subscription', () => getState(), { server: false })
  const tiers = useAsyncData('billing-tiers', () => listTiers(), { server: false })

  async function switchTier(input: ChangeTierInput) {
    const current = subscription.data.value
    if (!current) {
      throw new Error('Current subscription not loaded yet.')
    }
    const next = await changeTier(input, { tierSlug: current.tierSlug })
    // Reflect the new state immediately so the page doesn't flash an old tier
    // while the refresh round-trips.
    subscription.data.value = next
    return next
  }

  return {
    subscription,
    tiers,
    switchTier
  }
}
