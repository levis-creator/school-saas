import { z } from 'zod'
import type { RedeemedImpersonationToken } from '~~/server/features/impersonate/types'
import { setSchoolSessionCookie } from '~~/server/features/auth/sessionCookie'

const querySchema = z.object({
  ticket: z.string().min(1)
})

// Receives the opaque impersonation ticket from a top-level GET navigation,
// exchanges it server-to-server with the admin app for the actual school JWT,
// sets an httpOnly session cookie on this subdomain, and redirects to `/`.
//
// GET (not POST) is deliberate: SameSite=Lax cookies don't attach to
// cross-site POST redirects, so the school session would be missing on the
// very first request the browser sends after the redirect.
export default defineEventHandler(async (event) => {
  const parsed = await getValidatedQuery(event, querySchema.safeParse)
  if (!parsed.success) {
    throw createError({ statusCode: 400, statusMessage: 'Missing ticket' })
  }

  const { adminApiBase } = useRuntimeConfig(event)
  if (!adminApiBase) {
    throw createError({ statusCode: 500, statusMessage: 'Admin API base not configured' })
  }

  let token: RedeemedImpersonationToken
  try {
    token = await $fetch<RedeemedImpersonationToken>(`${adminApiBase}/api/impersonate/redeem`, {
      method: 'POST',
      body: { ticket: parsed.data.ticket }
    })
  } catch (err: unknown) {
    const status = (err as { statusCode?: number })?.statusCode
      ?? (err as { status?: number })?.status
    if (status === 400) {
      throw createError({ statusCode: 400, statusMessage: 'Invalid or expired impersonation link' })
    }
    if (status === 409) {
      throw createError({ statusCode: 409, statusMessage: 'This impersonation link has already been used' })
    }
    throw createError({ statusCode: 502, statusMessage: 'Could not contact admin service' })
  }

  setSchoolSessionCookie(event, {
    accessToken: token.accessToken,
    expiresAt: token.expiresAt,
    schoolId: token.schoolId,
    userId: token.userId,
    platformUserId: token.platformUserId
  })

  return sendRedirect(event, '/', 302)
})
