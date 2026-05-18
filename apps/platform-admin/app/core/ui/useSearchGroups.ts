import { createHttpSchoolsGateway } from '~/features/platform-schools/infrastructure/httpSchoolsGateway'
import { createListSchoolsUseCase } from '~/features/platform-schools/application/listSchoolsUseCase'
import { createHttpPlatformUsersGateway } from '~/features/platform-users/infrastructure/httpPlatformUsersGateway'
import { createListPlatformUsersUseCase } from '~/features/platform-users/application/listPlatformUsersUseCase'
import { createHttpAuditGateway } from '~/features/platform-audit/infrastructure/httpAuditGateway'
import { createListAuditLogsUseCase } from '~/features/platform-audit/application/listAuditLogsUseCase'
import { auditActionLabel } from '~/features/platform-audit/domain/types'

// Builds the dynamic groups for UDashboardSearch in the dashboard layout.
// Fires three independent fetches (5 rows each) once on layout mount; results
// dedupe across page navigations via useAsyncData's keying. The static "Go to"
// group is owned by the layout itself.
//
// Trade-off: 3 small parallel requests per authed session. Pre-fetching wins
// over open-on-demand because the palette must feel instant — typing in it
// and waiting on a roundtrip would be jarring.
export function useSearchGroups() {
  const api = useApi()

  // Schools — unique key vs. useRecentSchools' default to avoid colliding
  // with the dashboard home widget's cache entry.
  const schoolsQuery = useAsyncData(
    'search-groups-schools',
    () => createListSchoolsUseCase(createHttpSchoolsGateway(api))({ page: 1, pageSize: 5 }),
    { server: false }
  )

  const operatorsQuery = useAsyncData(
    'search-groups-operators',
    () => createListPlatformUsersUseCase(createHttpPlatformUsersGateway(api))({ page: 1, pageSize: 5 }),
    { server: false }
  )

  const auditQuery = useAsyncData(
    'search-groups-audit',
    () => createListAuditLogsUseCase(createHttpAuditGateway(api))({ page: 1, pageSize: 5 }),
    { server: false }
  )

  const groups = computed(() => {
    const out: SearchGroup[] = []

    const schools = schoolsQuery.data.value ?? []
    if (schools.length > 0) {
      out.push({
        id: 'schools',
        label: 'Schools',
        items: schools.map(s => ({
          label: s.name,
          suffix: `${s.subdomain}.soma.co.ke`,
          icon: 'i-lucide-school',
          to: `/schools/${s.id}`
        }))
      })
    }

    const operators = operatorsQuery.data.value?.items ?? []
    if (operators.length > 0) {
      out.push({
        id: 'operators',
        label: 'Operators',
        items: operators.map(o => ({
          label: `${o.firstName} ${o.lastName}`.trim(),
          suffix: o.email,
          icon: 'i-lucide-shield',
          to: '/users'
        }))
      })
    }

    const audits = auditQuery.data.value?.items ?? []
    if (audits.length > 0) {
      out.push({
        id: 'recent-audits',
        label: 'Recent audit entries',
        items: audits.map(a => ({
          label: `${auditActionLabel(a.action)} ${a.entityType}`,
          suffix: a.schoolSubdomain || (a.userEmail ?? 'system'),
          icon: 'i-lucide-scroll-text',
          to: '/audit'
        }))
      })
    }

    return out
  })

  return { groups }
}

interface SearchGroup {
  id: string
  label: string
  items: SearchItem[]
}

interface SearchItem {
  label: string
  suffix?: string
  icon: string
  to: string
}

// Re-exported so the layout can satisfy the prop's expected type without
// reaching into Nuxt UI's internals.
export type { SearchGroup, SearchItem }
