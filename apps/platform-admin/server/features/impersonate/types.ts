// Server-side transport types shared by handoff/redeem.

import type { ImpersonationTokenResponse } from '~/features/platform-impersonation/domain/types'

// What handoff.post.ts accepts: the token already minted by the backend +
// the school subdomain the browser should be sent to.
export interface HandoffRequest {
  token: ImpersonationTokenResponse
  subdomain: string
}

// What the school subdomain posts to redeem.post.ts to exchange the opaque
// ticket for the wrapped backend token.
export interface RedeemRequest {
  ticket: string
}

// The decoded ticket payload (after HMAC validation). NEVER serialize this
// directly to the wire — clients only see the encoded `ticket` string.
export interface TicketPayload {
  jti: string
  exp: number // unix seconds
  token: ImpersonationTokenResponse
}
