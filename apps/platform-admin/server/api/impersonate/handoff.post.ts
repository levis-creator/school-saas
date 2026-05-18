import type { H3Event } from 'h3'
import { z } from 'zod'
import { signTicket } from '~~/server/features/impersonate/ticket'
import type { HandoffRequest } from '~~/server/features/impersonate/types'

const bodySchema = z.object({
  token: z.object({
    accessToken: z.string().min(1),
    expiresAt: z.string().min(1),
    schoolId: z.string().min(1),
    userId: z.string().min(1),
    platformUserId: z.string().min(1)
  }),
  subdomain: z.string().min(1).regex(/^[a-z0-9-]+$/, 'invalid subdomain')
})

// CSRF defence: this route is invoked from the admin frontend itself (same
// origin). We require the Origin header to match to keep cross-site forms /
// requests out. The route would otherwise leak nothing on its own (the JWT
// has to be supplied in the body — an attacker can't get one without already
// being authed) but the origin check is cheap and reduces blast radius.
function originMatches(event: H3Event): boolean {
  const origin = getRequestHeader(event, 'origin')
  if (!origin) return false
  const host = getRequestHeader(event, 'host')
  if (!host) return false
  try {
    return new URL(origin).host === host
  } catch {
    return false
  }
}

export default defineEventHandler(async (event): Promise<{ redirectUrl: string }> => {
  if (!originMatches(event)) {
    throw createError({ statusCode: 403, statusMessage: 'Origin mismatch' })
  }

  const parsed = await readValidatedBody(event, bodySchema.safeParse)
  if (!parsed.success) {
    throw createError({
      statusCode: 400,
      statusMessage: 'Invalid handoff request',
      data: { issues: parsed.error.flatten() }
    })
  }

  const { token, subdomain } = parsed.data as HandoffRequest

  const { impersonationTicketSecret, schoolUrlTemplate } = useRuntimeConfig(event)
  if (!impersonationTicketSecret || impersonationTicketSecret.length < 16) {
    // Fail-closed: refuse to issue tickets without a real secret. The dev
    // default is long enough; this guards against the secret being unset.
    throw createError({ statusCode: 500, statusMessage: 'Impersonation secret not configured' })
  }

  const { ticket } = await signTicket({ token }, impersonationTicketSecret)

  const schoolBase = schoolUrlTemplate.replace('{subdomain}', subdomain)
  const redirectUrl = `${schoolBase}/api/impersonate/accept?ticket=${encodeURIComponent(ticket)}`
  return { redirectUrl }
})
