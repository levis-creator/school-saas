import { createSharedComposable } from '@vueuse/core'
import { createHttpSessionGateway } from '~/features/auth/infrastructure/httpSessionGateway'
import { createGetSchoolSessionUseCase } from '~/features/auth/application/getSchoolSessionUseCase'
import { createEndImpersonationUseCase } from '~/features/auth/application/endImpersonationUseCase'
import { createLoginUseCase } from '~/features/auth/application/loginUseCase'
import { createLogoutUseCase } from '~/features/auth/application/logoutUseCase'
import { createGetMeUseCase } from '~/features/auth/application/getMeUseCase'

// Composition root. Fetches once on mount (server-side path included, so SSR
// gets the value too) and exposes both the reactive session and actions for
// login/logout + the impersonation "end" fast path.
//
// Shared so every consumer reads the same reactive session — without this,
// the UserMenu + ImpersonationBanner + middleware would each issue their
// own /api/session call.
function _useSchoolSession() {
  const gateway = createHttpSessionGateway()
  const getSession = createGetSchoolSessionUseCase(gateway)
  const login = createLoginUseCase(gateway)
  const logout = createLogoutUseCase(gateway)
  const getMe = createGetMeUseCase(gateway)
  const endImpersonation = createEndImpersonationUseCase(gateway)

  const query = useAsyncData('school-session', () => getSession())

  async function signIn(email: string, password: string) {
    const session = await login(email, password)
    query.data.value = session
    return session
  }

  async function signOut(): Promise<void> {
    await logout()
    query.data.value = null
    if (import.meta.client) {
      await navigateTo('/login')
    }
  }

  async function endSession(): Promise<void> {
    const { redirectUrl } = await endImpersonation()
    // Server clears the cookie regardless of redirect outcome — but reflect
    // the cleared state in memory so the banner disappears immediately.
    query.data.value = null
    if (import.meta.client) {
      window.location.assign(redirectUrl)
    }
  }

  return {
    ...query,
    signIn,
    signOut,
    endSession,
    fetchMe: getMe
  }
}

export const useSchoolSession = createSharedComposable(_useSchoolSession)
