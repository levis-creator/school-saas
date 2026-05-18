import type { PlatformTier, UpdateTierInput } from '~/features/platform-tiers/domain/types'
import type { TiersGateway } from '~/features/platform-tiers/application/ports'

export type UpdateTierUseCase = (id: string, input: UpdateTierInput) => Promise<PlatformTier>

export function createUpdateTierUseCase(gateway: TiersGateway): UpdateTierUseCase {
  return (id, input) => gateway.update(id, input)
}
