// Global route guard: pages require a session unless they explicitly opt out
// via definePageMeta({ auth: false }). Mirrors platform-admin's pattern.
//
// Auth state is read from /api/session (the same cookie the proxy uses), so
// the server-side render path sees the same answer as the client.
declare module '#app' {
  interface PageMeta {
    auth?: false
  }
}

export default defineNuxtRouteMiddleware(async (to) => {
  if (to.meta.auth === false) return

  const { data: session, refresh } = useSchoolSession()

  // On the very first navigation after a fresh login the shared composable's
  // cache may still hold null — re-read so the redirect logic gets the new
  // cookie state without forcing a full page reload.
  if (!session.value && import.meta.client) {
    await refresh()
  }

  if (!session.value) {
    return navigateTo({
      path: '/login',
      query: to.fullPath === '/' ? undefined : { redirect: to.fullPath }
    })
  }
})
