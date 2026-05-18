import type { FetchOptions } from 'ofetch'

// Authed $fetch wrapper for calls that go DIRECTLY to the Soma backend
// (NUXT_PUBLIC_API_BASE). Adds the Bearer header from the session cookie
// and redirects to /login if the access token has expired or been revoked.
//
// For calls that need server-side cookie access (like /api/auth/*) keep using
// raw $fetch — those route through the Nuxt server, not the backend directly.
export function useApi() {
  const { authHeaders, logout } = useAuth()
  const { public: publicConfig } = useRuntimeConfig()
  const route = useRoute()

  return $fetch.create({
    baseURL: publicConfig.apiBase,
    onRequest({ options }) {
      const headers = new Headers(options.headers as HeadersInit | undefined)
      for (const [key, value] of Object.entries(authHeaders())) {
        headers.set(key, value)
      }
      options.headers = headers
    },
    async onResponseError({ response }) {
      if (response.status === 401) {
        // Token gone stale or revoked — drop the local session and bounce to login.
        await logout()
        await navigateTo({
          path: '/login',
          query: { redirect: route.fullPath }
        })
      }
    }
  } satisfies FetchOptions)
}
