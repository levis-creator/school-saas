// Page-scoped guard for school_owner-only routes. Opt-in via
//   definePageMeta({ middleware: ['owner-only'] })
//
// The global auth middleware already ensures a session exists; this one
// adds a role check on top so non-owners are bounced to home rather than
// shown an owner-only screen they'd 403 on the first action anyway.
export default defineNuxtRouteMiddleware(() => {
  const { data: session } = useSchoolSession()
  if (session.value?.roleSlug !== 'school_owner') {
    return navigateTo('/')
  }
})
