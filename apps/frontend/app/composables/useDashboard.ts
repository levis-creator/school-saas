import { createSharedComposable } from '@vueuse/core'

// Keyboard shortcuts shared across the dashboard chrome. Today there's only
// "go home" — modules will register their own as they land.
function _useDashboard() {
  const router = useRouter()
  defineShortcuts({
    'g-h': () => router.push('/')
  })
}

export const useDashboard = createSharedComposable(_useDashboard)
