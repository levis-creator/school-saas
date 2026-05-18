import { z } from 'zod'
import { verifyTicket } from '~~/server/features/impersonate/ticket'
import { consumeJti } from '~~/server/features/impersonate/ticketStore'
import type { ImpersonationTokenResponse } from '~/features/platform-impersonation/domain/types'

const bodySchema = z.object({
  ticket: z.string().min(1)
})

// Server-to-server redemption endpoint. The school subdomain calls this with
// the opaque ticket received from the browser; we verify the HMAC, check the
// jti hasn't been used, mark it consumed, and return the wrapped token.
//
// No origin check: this is called from another Nuxt server process (the school
// frontend), not from a browser. The ticket itself is the credential — only a
// holder of a valid, unused ticket can redeem it once.
//
// Returns the full ImpersonationTokenResponse so the school frontend can store
// the JWT however it sees fit (e.g. an httpOnly session cookie).
export default defineEventHandler(async (event): Promise<ImpersonationTokenResponse> => {
  const parsed = await readValidatedBody(event, bodySchema.safeParse)
  if (!parsed.success) {
    throw createError({ statusCode: 400, statusMessage: 'Invalid redeem request' })
  }

  const { impersonationTicketSecret } = useRuntimeConfig(event)
  const payload = await verifyTicket(parsed.data.ticket, impersonationTicketSecret)
  if (!payload) {
    throw createError({ statusCode: 400, statusMessage: 'Invalid or expired ticket' })
  }

  if (!consumeJti(payload.jti, payload.exp)) {
    throw createError({ statusCode: 409, statusMessage: 'Ticket already redeemed' })
  }

  return payload.token
})
