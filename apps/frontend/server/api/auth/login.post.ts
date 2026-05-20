import { z } from 'zod'
import { setSchoolSessionCookie } from '~~/server/features/auth/sessionCookie'
import { buildUpstreamUrl, extractSubdomain } from '~~/server/utils/upstreamUrl'

// Backend Soma.Modules.Identity LoginResponseDto. Camel-cased by ASP.NET's
// default JSON contract; ofetch leaves it as-is.
interface BackendLoginResponse {
  accessToken: string
  refreshToken: string
  expiresAt: string
  roleSlug: string
  permissions: string[]
  features: string[]
}

// What the Nuxt server route emits to the client. Token-free — the tokens stay
// in the httpOnly cookie so JS can't read them. The shape matches
// ClientSafeSchoolSession + a `userId` we mint from the JWT.
interface ClientLoginResponse {
  expiresAt: string
  schoolId: string
  userId: string
  roleSlug: string
  permissions: readonly string[]
  features: readonly string[]
}

const bodySchema = z.object({
  email: z.string().email(),
  password: z.string().min(1)
})

// Decode the JWT body without verifying — we only need sub/school_id to
// hydrate the cookie. The token's authenticity is guaranteed by the upstream
// API that just issued it; we'll let the backend itself re-verify on every
// proxied call.
function readClaim(jwt: string, claim: string): string | null {
  const parts = jwt.split('.')
  if (parts.length < 2) return null
  try {
    const b64 = parts[1]!.replace(/-/g, '+').replace(/_/g, '/')
    const padded = b64 + '='.repeat((4 - (b64.length % 4)) % 4)
    const binary = atob(padded)
    const bytes = Uint8Array.from(binary, c => c.charCodeAt(0))
    const payload = JSON.parse(new TextDecoder().decode(bytes)) as Record<string, unknown>
    const v = payload[claim]
    return typeof v === 'string' ? v : null
  } catch {
    return null
  }
}

// Login proxy: forwards email/password to the backend at the school's
// subdomain (the backend resolves the tenant from Host), strips the refresh
// token into the httpOnly cookie, and returns a token-free session shape to
// the client.
export default defineEventHandler(async (event): Promise<ClientLoginResponse> => {
  const parsed = await readValidatedBody(event, bodySchema.safeParse)
  if (!parsed.success) {
    throw createError({
      statusCode: 400,
      statusMessage: 'Invalid request',
      data: { issues: parsed.error.flatten() }
    })
  }

  // The backend's AuthController returns 400 "School not resolved" if the
  // request didn't arrive on a school subdomain. Short-circuit here with a
  // clearer error so the UI doesn't have to disambiguate it from bad creds.
  const subdomain = extractSubdomain(event)
  if (!subdomain) {
    throw createError({
      statusCode: 400,
      statusMessage: 'Visit your school subdomain to sign in (e.g. acme.soma.co.ke).'
    })
  }

  const url = buildUpstreamUrl(event, '/auth/login')

  let backend: BackendLoginResponse
  try {
    backend = await $fetch<BackendLoginResponse>(url, {
      method: 'POST',
      body: parsed.data
    })
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, status?: number })?.statusCode
      ?? (err as { status?: number })?.status
      ?? 500
    if (status === 401 || status === 400) {
      throw createError({ statusCode: 401, statusMessage: 'Invalid email or password' })
    }
    throw createError({ statusCode: 502, statusMessage: 'Authentication service unavailable' })
  }

  // school_id and sub claims come straight from the JWT we just got back.
  // Falling back to empty string would let the cookie validation step reject
  // the session immediately, which is what we want if the JWT is malformed.
  const schoolId = readClaim(backend.accessToken, 'school_id') ?? ''
  const userId = readClaim(backend.accessToken, 'sub') ?? ''

  if (!schoolId || !userId) {
    throw createError({ statusCode: 502, statusMessage: 'Malformed access token from auth service' })
  }

  setSchoolSessionCookie(event, {
    accessToken: backend.accessToken,
    refreshToken: backend.refreshToken,
    expiresAt: backend.expiresAt,
    schoolId,
    userId,
    roleSlug: backend.roleSlug,
    permissions: backend.permissions,
    features: backend.features
  })

  return {
    expiresAt: backend.expiresAt,
    schoolId,
    userId,
    roleSlug: backend.roleSlug,
    permissions: backend.permissions,
    features: backend.features
  }
})
