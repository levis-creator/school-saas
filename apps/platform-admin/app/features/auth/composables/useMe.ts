import { createHttpAuthGateway } from '~/features/auth/infrastructure/httpAuthGateway'
import { createGetMeUseCase } from '~/features/auth/application/getMeUseCase'

// Reactive read-through to /platform/me. Used by the profile page (and any
// other surface that wants the operator's own email/name beyond what the
// session cookie carries).
//
// We rebuild the gateway each call rather than threading useAuth — useAuth is
// the wrong abstraction here (it's about session lifecycle), and a one-shot
// fetch doesn't need the full composition root.
export function useMe() {
  const { session } = useAuth()
  const gateway = createHttpAuthGateway(() => session.value?.accessToken)
  const getMe = createGetMeUseCase(gateway)

  return useAsyncData('platform-me', () => getMe(), { server: false })
}
