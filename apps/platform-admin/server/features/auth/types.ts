// Server-side transport types: mirrors the backend Soma.Modules.Identity
// LoginResponseDto. The client never sees `refreshToken` — the server strips
// it and stows it in an httpOnly cookie before responding.

export interface BackendLoginResponse {
  accessToken: string
  refreshToken: string
  expiresAt: string
  roleSlug: string
  permissions: string[]
  features: string[]
}

// What the Nuxt server route emits to the client. Shape matches the client's
// PlatformSession domain type one-for-one — kept as a distinct symbol here to
// preserve the layer boundary (server doesn't import client domain).
export type ClientSessionResponse = Omit<BackendLoginResponse, 'refreshToken'>
