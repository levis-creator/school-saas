import type { BillingGateway } from '~/features/billing/application/ports'
import type { PublicTier } from '~/features/billing/domain/types'

export type ListPublicTiersUseCase = () => Promise<PublicTier[]>

// Filters out inactive tiers up-front so the upgrade page never offers
// something the backend would reject at submit time. Sorts by SortOrder so
// the visual order matches the marketing/pricing page.
export function createListPublicTiersUseCase(
  gateway: BillingGateway
): ListPublicTiersUseCase {
  return async () => {
    const tiers = await gateway.listTiers()
    return tiers
      .filter(t => t.isActive)
      .sort((a, b) => a.sortOrder - b.sortOrder)
  }
}
