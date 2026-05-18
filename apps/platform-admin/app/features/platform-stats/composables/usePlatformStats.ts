import { createGetStatsUseCase } from '~/features/platform-stats/application/getStatsUseCase'
import { createHttpStatsGateway } from '~/features/platform-stats/infrastructure/httpStatsGateway'

// Composition root for the platform-stats feature. Wires the authed HTTP
// client (core/http/useApi) → gateway → use case, then returns Nuxt's
// useAsyncData payload so pages get reactive {data, pending, error, refresh}.
//
// `server: false` because the backend call needs the bearer token, which only
// exists client-side. On first paint the cards show their skeleton state.
export function usePlatformStats() {
  const api = useApi()
  const gateway = createHttpStatsGateway(api)
  const getStats = createGetStatsUseCase(gateway)

  return useAsyncData('platform-stats', () => getStats(), { server: false })
}
