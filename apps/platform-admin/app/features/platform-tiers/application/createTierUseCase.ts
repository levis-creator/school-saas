import type { CreateTierInput, PlatformTier } from '~/features/platform-tiers/domain/types'
import type { TiersGateway } from '~/features/platform-tiers/application/ports'

export type CreateTierUseCase = (input: CreateTierInput) => Promise<PlatformTier>

export function createCreateTierUseCase(gateway: TiersGateway): CreateTierUseCase {
  return input => gateway.create(input)
}
