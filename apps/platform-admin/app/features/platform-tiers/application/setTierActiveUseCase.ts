import type { PlatformTier } from '~/features/platform-tiers/domain/types'
import type { TiersGateway } from '~/features/platform-tiers/application/ports'

export type SetTierActiveUseCase = (id: string, active: boolean) => Promise<PlatformTier>

// One use case for both verbs because the page only ever asks "set to active /
// set to inactive" — keeping a single entry point avoids leaking the verb split
// into the UI layer.
export function createSetTierActiveUseCase(gateway: TiersGateway): SetTierActiveUseCase {
  return (id, active) => active ? gateway.activate(id) : gateway.deactivate(id)
}
