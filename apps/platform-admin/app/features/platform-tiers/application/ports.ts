import type { CreateTierInput, FeatureCatalogEntry, PlatformTier, UpdateTierInput } from '~/features/platform-tiers/domain/types'

export interface ListTiersParams {
  includeInactive?: boolean
}

export interface TiersGateway {
  list(params: ListTiersParams): Promise<PlatformTier[]>
  get(id: string): Promise<PlatformTier>
  create(input: CreateTierInput): Promise<PlatformTier>
  update(id: string, input: UpdateTierInput): Promise<PlatformTier>
  activate(id: string): Promise<PlatformTier>
  deactivate(id: string): Promise<PlatformTier>
  featureCatalog(): Promise<FeatureCatalogEntry[]>
}
