import type { BillingGateway } from '~/features/billing/application/ports'
import type { ChangeTierInput, SubscriptionState } from '~/features/billing/domain/types'
import {
  MissingTargetTierError,
  SameTierSelectedError
} from '~/features/billing/domain/errors'

export type ChangeTierUseCase = (
  input: ChangeTierInput,
  current: { tierSlug: string }
) => Promise<SubscriptionState>

export function createChangeTierUseCase(gateway: BillingGateway): ChangeTierUseCase {
  return async (input, current) => {
    const slug = input.targetTierSlug.trim().toLowerCase()
    if (!slug) {
      throw new MissingTargetTierError()
    }
    if (slug === current.tierSlug.toLowerCase()) {
      throw new SameTierSelectedError(slug)
    }
    return await gateway.changeTier({ targetTierSlug: slug })
  }
}
