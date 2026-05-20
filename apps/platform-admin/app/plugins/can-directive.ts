import {
  canDirectiveMounted,
  canDirectiveUnmounted,
  type CanDirectiveValue,
  type CanElement
} from '~/core/auth/canDirective'
import type { DirectiveBinding } from 'vue'

// Registers v-can globally. mounted/updated run via runWithContext so the
// directive can call useAccess (which transitively touches useCookie via
// useAuth) safely — those composables need a Nuxt app context to resolve.
export default defineNuxtPlugin((nuxtApp) => {
  nuxtApp.vueApp.directive<CanElement, CanDirectiveValue>('can', {
    mounted(el, binding) {
      nuxtApp.runWithContext(() => canDirectiveMounted(el, binding as DirectiveBinding<CanDirectiveValue>))
    },
    updated(el, binding) {
      nuxtApp.runWithContext(() => canDirectiveMounted(el, binding as DirectiveBinding<CanDirectiveValue>))
    },
    unmounted(el) {
      canDirectiveUnmounted(el)
    }
  })
})
