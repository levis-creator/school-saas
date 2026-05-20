import type { Directive, DirectiveBinding } from 'vue'
import { effectScope, watchEffect } from 'vue'

// Terse form for hiding single elements based on permission and/or feature.
//
// Usage:
//   <UButton v-can="'platform.features.write'">Save</UButton>
//   <UButton v-can="{ can: 'platform.features.write', feature: 'feature:reports' }">
//
// Implementation note: directives can't unmount their host element (that's the
// parent component's render job), so this toggles `display: none` — i.e.
// v-show semantics, not v-if. For full DOM removal or fallback content,
// reach for <PermissionGuard>. For a visible-but-disabled actionable control,
// reach for <AccessButton>.
export type CanDirectiveValue = string | { can?: string, feature?: string } | undefined | null

export interface CanElement extends HTMLElement {
  _canScope?: ReturnType<typeof effectScope>
  _canOriginalDisplay?: string
}

function parseValue(value: CanDirectiveValue): { can?: string, feature?: string } {
  if (!value) return {}
  if (typeof value === 'string') return { can: value }
  return value
}

function applyDecision(el: CanElement, allowed: boolean) {
  if (allowed) {
    if (el._canOriginalDisplay !== undefined) {
      el.style.display = el._canOriginalDisplay
      el._canOriginalDisplay = undefined
    }
    return
  }
  if (el._canOriginalDisplay === undefined) {
    // Stash the inline display before hiding so we can restore it later if
    // access flips back to allowed (e.g. after /me reconcile).
    el._canOriginalDisplay = el.style.display
  }
  el.style.display = 'none'
}

// Hooks are exported separately so the plugin can wrap mounted/updated in
// nuxtApp.runWithContext — the watchEffect inside reaches useAuth() →
// useCookie() which require a Nuxt context to resolve.
export function canDirectiveMounted(el: CanElement, binding: DirectiveBinding<CanDirectiveValue>) {
  el._canScope?.stop()
  const scope = effectScope()
  el._canScope = scope
  scope.run(() => {
    const decision = useAccess(parseValue(binding.value))
    watchEffect(() => applyDecision(el, decision.value.allowed))
  })
}

export function canDirectiveUnmounted(el: CanElement) {
  el._canScope?.stop()
  el._canScope = undefined
}

// Plain Vue directive without Nuxt context wrapping. Useful for tests that
// already provide context (e.g. mountSuspended); production usage goes
// through the can-directive plugin which wraps these for safety.
export const vCan: Directive<CanElement, CanDirectiveValue> = {
  mounted: canDirectiveMounted,
  updated: canDirectiveMounted,
  unmounted: canDirectiveUnmounted
}
