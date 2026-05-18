import type { PlatformRoleSlug } from '~/features/auth/domain/types'
import { isSessionActive } from '~/features/auth/domain/types'
import { createHttpAuthGateway } from '~/features/auth/infrastructure/httpAuthGateway'
import { useCookieSessionStore } from '~/features/auth/infrastructure/cookieSessionStore'
import { createLoginUseCase } from '~/features/auth/application/loginUseCase'
import { createLogoutUseCase } from '~/features/auth/application/logoutUseCase'
import { createGetMeUseCase } from '~/features/auth/application/getMeUseCase'

// Composition root for the auth feature in the UI layer:
// - assemble the gateway (transport) + store (persistence)
// - bind the use cases to those concrete deps
// - expose a Vue-reactive API to pages/components/middleware
//
// NOTE: useApi() depends on useAuth() for the Bearer header, so useAuth must
// NOT depend on useApi(). The gateway reads the current bearer via the closure
// over `session` on demand — no circular import.
export function useAuth() {
  const { store, ref: session } = useCookieSessionStore()
  const gateway = createHttpAuthGateway(() => session.value?.accessToken)

  const login = createLoginUseCase(gateway, store)
  const logout = createLogoutUseCase(gateway, store)
  const getMe = createGetMeUseCase(gateway)

  const isAuthenticated = computed(() => isSessionActive(session.value))

  function authHeaders(): Record<string, string> {
    return session.value?.accessToken
      ? { Authorization: `Bearer ${session.value.accessToken}` }
      : {}
  }

  // Reconcile the persisted session against the backend's view. We only patch
  // the fields the /me endpoint actually returns — accessToken/expiresAt stay
  // untouched (those are the refresh path's job).
  async function refreshFromMe(): Promise<void> {
    const current = session.value
    if (!current) return
    const me = await getMe()
    store.set({
      ...current,
      roleSlug: me.roleSlug as PlatformRoleSlug,
      permissions: me.permissions
    })
  }

  return {
    session: readonly(session),
    isAuthenticated,
    login,
    logout,
    refreshFromMe,
    authHeaders
  }
}
