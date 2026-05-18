import type { PlatformTier } from '~/features/platform-tiers/domain/types'
import type { ListTiersParams, TiersGateway } from '~/features/platform-tiers/application/ports'

export type ListTiersUseCase = (params?: ListTiersParams) => Promise<PlatformTier[]>

export function createListTiersUseCase(gateway: TiersGateway): ListTiersUseCase {
  return (params = {}) => gateway.list(params)
}
