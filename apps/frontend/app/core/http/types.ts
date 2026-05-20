// Structural type of the authed API client the per-feature gateways accept.
// Defined here so the infrastructure layer doesn't depend on ofetch's
// internal `$Fetch` (which drifts across versions) or import from composables.
export type ApiClient = ReturnType<typeof $fetch.create>

// Response shape for the backend's 402 Payment Required, emitted by
// FeatureAuthorizationResultHandler when a tier doesn't include a feature.
// The header X-Upgrade-Feature carries the same code — either source works.
export interface FeatureNotAvailableBody {
  error: 'feature_not_available'
  feature: string
  upgrade_url: string
}

// Response shape for the backend's 503 Service Unavailable, emitted when an
// operator has globally killed a feature via the kill switch. UI shows a
// maintenance banner instead of an upgrade prompt.
export interface FeatureUnavailableBody {
  error: 'feature_unavailable'
  feature: string
  message: string
}
