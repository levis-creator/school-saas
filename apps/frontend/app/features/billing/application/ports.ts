import type {
  ChangeTierInput,
  PublicTier,
  SubscriptionState
} from '~/features/billing/domain/types'

export interface BillingGateway {
  // GET /billing/subscription — current school's live subscription.
  getSubscription(): Promise<SubscriptionState>
  // GET /public/pricing — public tier catalog. No auth required.
  listTiers(): Promise<PublicTier[]>
  // POST /billing/subscription/change-tier — switch the school to a new tier.
  changeTier(input: ChangeTierInput): Promise<SubscriptionState>
}
