import { createHttpAuditGateway } from '~/features/platform-audit/infrastructure/httpAuditGateway'
import { createGetAuditLogUseCase } from '~/features/platform-audit/application/getAuditLogUseCase'

// Imperative loader used by the detail dialog — explicit fetch when the user
// clicks a row, rather than tying the detail to a route param.
export function useAuditLogDetail() {
  const api = useApi()
  const gateway = createHttpAuditGateway(api)
  return createGetAuditLogUseCase(gateway)
}
