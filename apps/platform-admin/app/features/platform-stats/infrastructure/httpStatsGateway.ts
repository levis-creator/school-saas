import type { ApiClient } from '~/core/http/types'
import type { StatsGateway } from '~/features/platform-stats/application/ports'
import type { PlatformStats } from '~/features/platform-stats/domain/types'

// Backend returns the DTO shape one-for-one (camelCased by the ASP.NET defaults).
// We type the transport boundary here, not in the domain.
type BackendStatsResponse = PlatformStats

export function createHttpStatsGateway(api: ApiClient): StatsGateway {
  return {
    async getStats() {
      return await api<BackendStatsResponse>('/platform/stats')
    }
  }
}
