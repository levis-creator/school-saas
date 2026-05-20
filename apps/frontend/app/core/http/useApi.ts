import type { ApiClient, FeatureNotAvailableBody, FeatureUnavailableBody } from '~/core/http/types'
import { useUpgradeRequired } from '~/features/upgrade-required/composables/useUpgradeRequired'
import { useFeatureUnavailable } from '~/features/feature-unavailable/composables/useFeatureUnavailable'

// Authed API client for the school dashboard. All requests go to the
// same-origin /api/proxy/* Nuxt server route which forwards the bearer token
// from the httpOnly school session cookie.
//
// Two feature-gate statuses are intercepted globally so every gateway gets
// the right surface for free:
//   - 402 → tier doesn't include the feature (X-Upgrade-Feature). Opens the
//     upgrade modal.
//   - 503 → an operator killed the feature (X-Feature-Status: disabled).
//     Opens the maintenance banner with the admin's message.
//
// 401 is left to the caller to handle (typically: redirect to /login). We
// don't redirect here to avoid stomping on flows that legitimately probe an
// endpoint without a session.
export function useApi(): ApiClient {
  const upgrade = useUpgradeRequired()
  const featureUnavailable = useFeatureUnavailable()

  return $fetch.create({
    baseURL: '/api/proxy',
    onResponseError({ response }) {
      if (response.status === 402) {
        const headerFeature = response.headers.get('x-upgrade-feature')
        const body = response._data as FeatureNotAvailableBody | undefined
        const feature = headerFeature ?? body?.feature ?? null
        const upgradeUrl = body?.upgrade_url ?? '/billing/upgrade'
        upgrade.open({ feature, upgradeUrl })
        return
      }

      if (response.status === 503 && response.headers.get('x-feature-status') === 'disabled') {
        const body = response._data as FeatureUnavailableBody | undefined
        featureUnavailable.open({
          feature: body?.feature ?? null,
          message: body?.message ?? null
        })
      }
    }
  })
}
