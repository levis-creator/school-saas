import type { Ref } from 'vue'
import type { ListAuditLogsParams } from '~/features/platform-audit/application/ports'
import { createHttpAuditGateway } from '~/features/platform-audit/infrastructure/httpAuditGateway'
import { createListAuditLogsUseCase } from '~/features/platform-audit/application/listAuditLogsUseCase'

// Composition root for the audit log list view. Reactive paginated query
// that re-runs whenever the params ref changes (filter or page).
export function useAuditLogs(params: Ref<ListAuditLogsParams>) {
  const api = useApi()
  const gateway = createHttpAuditGateway(api)
  const list = createListAuditLogsUseCase(gateway)

  return useAsyncData(
    'platform-audit-log',
    () => list(params.value),
    { server: false, watch: [params] }
  )
}
