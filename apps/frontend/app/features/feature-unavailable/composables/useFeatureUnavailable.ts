import type { FeatureUnavailableContext } from '~/features/feature-unavailable/domain/types'

// Module-level singletons: exactly one maintenance banner is mounted globally
// (in app.vue), and every call site — useApi's 503 interceptor today, possibly
// an imperative trigger later — mutates the same ref. Mirrors
// useUpgradeRequired; module-level keeps the surface tiny and SSR-safe because
// the banner is client-only.
const open = ref(false)
const context = ref<FeatureUnavailableContext | null>(null)

// Tiny dedup so a flurry of parallel 503s (a dashboard page that fans out to
// several endpoints all gated on the same killed feature) opens the banner
// once instead of thrashing it.
let lastOpenedAt = 0
const DEBOUNCE_MS = 500

export function useFeatureUnavailable() {
  function openBanner(ctx: FeatureUnavailableContext) {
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
    open: openBanner,
    close,
    isOpen: open,
    context
  }
}
