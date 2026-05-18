import type { ApiClient } from '~/core/http/types'
import type { ImpersonationGateway } from '~/features/platform-impersonation/application/ports'
import type {
  ImpersonationHandoffResponse,
  ImpersonationTokenResponse
} from '~/features/platform-impersonation/domain/types'

// Two transports: `api` is the authed backend client (Bearer + 401 redirect);
// the handoff hits a same-origin Nuxt server route via raw $fetch (no Bearer
// needed — the route is gated on the same browser session). Splitting keeps
// each call using the appropriate auth path.
export function createHttpImpersonationGateway(api: ApiClient): ImpersonationGateway {
  return {
    async start({ schoolId, userId, reason }) {
      return await api<ImpersonationTokenResponse>('/platform/impersonate/start', {
        method: 'POST',
        body: { schoolId, userId, reason }
      })
    },
    async handoff({ token, subdomain }) {
      return await $fetch<ImpersonationHandoffResponse>('/api/impersonate/handoff', {
        method: 'POST',
        body: { token, subdomain }
      })
    }
  }
}
