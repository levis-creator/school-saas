// Inputs the operator supplies before we POST to /platform/impersonate/start.
// userId is the SCHOOL user being impersonated (not the platform user). Subdomain
// drives the handoff redirect URL — it isn't sent to the backend but the use
// case needs it to construct the school URL the browser navigates to.
export interface StartImpersonationInput {
  schoolId: string
  subdomain: string
  userId: string
  reason: string
}

// Mirrors backend Soma.Modules.Platform.Dtos.ImpersonationTokenDto.
export interface ImpersonationTokenResponse {
  accessToken: string
  expiresAt: string
  schoolId: string
  userId: string
  platformUserId: string
}

// What the local handoff route returns: a URL the browser navigates to on the
// school subdomain. The token never appears in this URL — only an opaque,
// signed, single-use ticket.
export interface ImpersonationHandoffResponse {
  redirectUrl: string
}
