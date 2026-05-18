// Reconciles the persisted cookie session against /platform/me on app boot
// and whenever the tab regains focus. Keeps useCan / sidebar gating in sync
// with backend role/permission edits made mid-session.
//
// Failures are swallowed: a stale session is better than a hard error here.
// If the token is genuinely revoked, useApi()'s 401 interceptor will redirect
// to /login on the next real call.
export default defineNuxtPlugin(() => {
  const { isAuthenticated, refreshFromMe } = useAuth()

  async function reconcile(): Promise<void> {
    if (!isAuthenticated.value) return
    try {
      await refreshFromMe()
    } catch {
      // see comment above
    }
  }

  onNuxtReady(() => {
    void reconcile()
  })

  if (import.meta.client) {
    window.addEventListener('focus', () => {
      void reconcile()
    })
  }
})
