import type { Ref } from 'vue'
import type { SessionStore } from '~/features/auth/application/ports'
import type { PlatformSession } from '~/features/auth/domain/types'

const COOKIE_NAME = 'soma_platform_session'
const MAX_AGE_SECONDS = 15 * 60 // Matches backend access-token lifetime.

// Returns BOTH the SessionStore port AND the reactive ref the composable needs
// to expose for computed isAuthenticated, UI reactivity, etc. The store is the
// pure side; the ref is the Nuxt-reactive side.
export function useCookieSessionStore(): {
  store: SessionStore
  ref: Ref<PlatformSession | null>
} {
  // The high-value refresh token lives in an httpOnly cookie set server-side
  // (see server/features/auth/refreshCookie.ts). This cookie just persists the
  // session shape across reloads within the access-token lifetime.
  const cookie = useCookie<PlatformSession | null>(COOKIE_NAME, {
    default: () => null,
    maxAge: MAX_AGE_SECONDS,
    sameSite: 'lax',
    secure: !import.meta.dev,
    path: '/'
  })

  const store: SessionStore = {
    get: () => cookie.value,
    set: (session) => {
      cookie.value = session
    }
  }

  return { store, ref: cookie }
}
