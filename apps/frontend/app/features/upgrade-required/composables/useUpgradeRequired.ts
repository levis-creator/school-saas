import type { UpgradeRequiredContext } from '~/features/upgrade-required/domain/types'

// Module-level singletons: there must be exactly one modal mounted globally
// (in app.vue), and every call site — useApi's 402 interceptor, an
// imperative "show upgrade for X" trigger from a button — needs to mutate
// the same ref. useState() would also work; module-level keeps the surface
// tiny and SSR-safe because the modal is client-only.
const open = ref(false)
const context = ref<UpgradeRequiredContext | null>(null)

// Tiny dedup so a flurry of parallel 402s (e.g. a dashboard page that fans
// out to 5 endpoints all gated on the same feature) opens the modal once
// for the first response instead of thrashing.
let lastOpenedAt = 0
const DEBOUNCE_MS = 500

export function useUpgradeRequired() {
  function openModal(ctx: UpgradeRequiredContext) {
    const now = Date.now()
    if (open.value && now - lastOpenedAt < DEBOUNCE_MS) {
      return
    }
    lastOpenedAt = now
    context.value = ctx
    open.value = true
  }

  function close() {
    open.value = false
  }

  return {
    open: openModal,
    close,
    isOpen: open,
    context
  }
}
