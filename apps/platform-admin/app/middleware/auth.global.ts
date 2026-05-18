import type { PlatformSession } from '~/features/auth/domain/types'

// Pure decision function — kept separate from the navigation side effects so
// it can be unit-tested without spinning up the full Nuxt route environment.
// Returns:
//   - { kind: 'allow' }      → continue navigation
//   - { kind: 'redirectLogin', redirect } → not authed, push to /login
//   - { kind: 'redirectHome' }            → authed user visiting /login
//   - { kind: 'redirectForbidden' }       → authed but missing the route's permission
type Decision
  = | { kind: 'allow' }
    | { kind: 'redirectLogin', redirect: string }
    | { kind: 'redirectHome' }
    | { kind: 'redirectForbidden' }

interface RouteCtx {
  path: string
  fullPath: string
  isPublic: boolean
  requiredPermission?: string
}

export function decideRoute(route: RouteCtx, session: PlatformSession | null, isAuthenticated: boolean): Decision {
  if (isAuthenticated && route.path === '/login') {
    return { kind: 'redirectHome' }
  }
  if (route.isPublic) {
    return { kind: 'allow' }
  }
  if (!isAuthenticated) {
    return { kind: 'redirectLogin', redirect: route.fullPath }
  }
  // Mirror useCan: super_admin bypasses all permission checks. Required to
  // match backend PlatformPermissionHandler behavior so the UI doesn't strip
  // pages from super_admin that the backend would allow.
  if (route.requiredPermission && session) {
    if (session.roleSlug === 'super_admin') return { kind: 'allow' }
    if (!session.permissions.includes(route.requiredPermission)) {
      return { kind: 'redirectForbidden' }
    }
  }
  return { kind: 'allow' }
}

export default defineNuxtRouteMiddleware((to) => {
  const { isAuthenticated, session } = useAuth()

  const decision = decideRoute(
    {
      path: to.path,
      fullPath: to.fullPath,
      isPublic: to.meta.auth === false,
      requiredPermission: typeof to.meta.permission === 'string' ? to.meta.permission : undefined
    },
    session.value,
    isAuthenticated.value
  )

  switch (decision.kind) {
    case 'redirectHome':
      return navigateTo('/')
    case 'redirectLogin':
      return navigateTo({ path: '/login', query: { redirect: decision.redirect } })
    case 'redirectForbidden':
      return navigateTo('/forbidden')
    case 'allow':
      return
  }
})
