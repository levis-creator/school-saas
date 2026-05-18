import type { ImpersonationGateway } from '~/features/platform-impersonation/application/ports'
import type { StartImpersonationInput } from '~/features/platform-impersonation/domain/types'
import { MissingImpersonationReasonError } from '~/features/platform-impersonation/domain/errors'

export type StartImpersonationUseCase = (input: StartImpersonationInput) => Promise<{ redirectUrl: string }>

// Orchestrates the two-stage handoff:
// 1. Ask the backend to mint a school-scheme JWT for the target user.
// 2. Ask our own Nuxt server route to wrap it in a signed, short-lived ticket
//    and produce the URL the browser navigates to.
//
// The high-value JWT NEVER appears in the URL — only the opaque ticket does —
// so it can't leak via Referer, browser history, or server access logs.
export function createStartImpersonationUseCase(
  gateway: ImpersonationGateway
): StartImpersonationUseCase {
  return async (input) => {
    if (!input.reason || input.reason.trim().length === 0) {
      throw new MissingImpersonationReasonError()
    }
    const token = await gateway.start({
      schoolId: input.schoolId,
      userId: input.userId,
      reason: input.reason.trim()
    })
    const handoff = await gateway.handoff({ token, subdomain: input.subdomain })
    return { redirectUrl: handoff.redirectUrl }
  }
}
