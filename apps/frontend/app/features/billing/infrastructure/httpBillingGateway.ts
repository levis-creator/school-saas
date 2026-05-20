import type { ApiClient } from '~/core/http/types'
import type { BillingGateway } from '~/features/billing/application/ports'
import type {
  ChangeTierInput,
  PublicTier,
  SubscriptionState
} from '~/features/billing/domain/types'

export function createHttpBillingGateway(api: ApiClient): BillingGateway {
  return {
    async getSubscription() {
      return await api<SubscriptionState>('/billing/subscription')
    },
    async listTiers() {
      // Public endpoint — still goes through the proxy so the response shape
      // and CORS handling stays consistent. The proxy attaches the bearer
      // anyway; the backend ignores it for public routes.
      return await api<PublicTier[]>('/public/pricing')
    },
    async changeTier(input: ChangeTierInput) {
      return await api<SubscriptionState>('/billing/subscription/change-tier', {
        method: 'POST',
        body: input
      })
    }
  }
}
