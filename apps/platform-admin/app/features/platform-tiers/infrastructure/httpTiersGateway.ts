import type { ApiClient } from '~/core/http/types'
import type { ListTiersParams, TiersGateway } from '~/features/platform-tiers/application/ports'
import type { CreateTierInput, FeatureCatalogEntry, PlatformTier, UpdateTierInput } from '~/features/platform-tiers/domain/types'

export function createHttpTiersGateway(api: ApiClient): TiersGateway {
  return {
    async list({ includeInactive }: ListTiersParams) {
      return await api<PlatformTier[]>('/platform/tiers', {
        params: { includeInactive }
      })
    },
    async get(id: string) {
      return await api<PlatformTier>(`/platform/tiers/${id}`)
    },
    async create(input: CreateTierInput) {
      return await api<PlatformTier>('/platform/tiers', {
        method: 'POST',
        body: input
      })
    },
    async update(id: string, input: UpdateTierInput) {
      return await api<PlatformTier>(`/platform/tiers/${id}`, {
        method: 'PUT',
        body: input
      })
    },
    async activate(id: string) {
      return await api<PlatformTier>(`/platform/tiers/${id}/activate`, {
        method: 'POST'
      })
    },
    async deactivate(id: string) {
      return await api<PlatformTier>(`/platform/tiers/${id}/deactivate`, {
        method: 'POST'
      })
    },
    async featureCatalog() {
      return await api<FeatureCatalogEntry[]>('/platform/tiers/feature-catalog')
    }
  }
}
