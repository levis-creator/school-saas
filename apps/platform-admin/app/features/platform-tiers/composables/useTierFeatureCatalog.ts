import { createHttpTiersGateway } from '~/features/platform-tiers/infrastructure/httpTiersGateway'

// Wrapped in useAsyncData with a stable key so all consumers share the same
// cached payload — the catalog is static for the session, no point refetching
// it every time the form opens.
export function useTierFeatureCatalog() {
  const api = useApi()
  const gateway = createHttpTiersGateway(api)

  return useAsyncData(
    'platform-tiers-feature-catalog',
    () => gateway.featureCatalog(),
    { server: false }
  )
}
