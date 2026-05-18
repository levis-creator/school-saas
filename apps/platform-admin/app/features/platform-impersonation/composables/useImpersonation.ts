import type { StartImpersonationInput } from '~/features/platform-impersonation/domain/types'
import { createHttpImpersonationGateway } from '~/features/platform-impersonation/infrastructure/httpImpersonationGateway'
import { createStartImpersonationUseCase } from '~/features/platform-impersonation/application/startImpersonationUseCase'

// Composition root for the impersonation feature. Returns a single imperative
// action: `impersonate(input)` mints the school-scheme JWT, wraps it in a
// signed ticket, and navigates the browser to the school subdomain.
export function useImpersonation() {
  const api = useApi()
  const gateway = createHttpImpersonationGateway(api)
  const start = createStartImpersonationUseCase(gateway)

  async function impersonate(input: StartImpersonationInput): Promise<void> {
    const { redirectUrl } = await start(input)
    if (import.meta.client) {
      window.location.assign(redirectUrl)
    }
  }

  return { impersonate }
}
