import type { Ref } from 'vue'
import type {
  InvoicesGateway,
  ListInvoicesParams
} from '~/features/platform-invoices/application/ports'
import { createHttpInvoicesGateway } from '~/features/platform-invoices/infrastructure/httpInvoicesGateway'
import { createListInvoicesUseCase } from '~/features/platform-invoices/application/listInvoicesUseCase'
import { createMarkInvoicePaidUseCase } from '~/features/platform-invoices/application/markInvoicePaidUseCase'
import { createVoidInvoiceUseCase } from '~/features/platform-invoices/application/voidInvoiceUseCase'
import type {
  MarkInvoicePaidInput,
  VoidInvoiceInput
} from '~/features/platform-invoices/domain/types'

// Composition root for the invoices list view. List state is driven by the
// reactive `params` ref; mark-paid + void refresh the list on success so the
// table reflects the new status without a manual reload.
export function usePlatformInvoices(params?: Ref<ListInvoicesParams>) {
  const api = useApi()
  const gateway: InvoicesGateway = createHttpInvoicesGateway(api)
  const list = createListInvoicesUseCase(gateway)
  const markPaid = createMarkInvoicePaidUseCase(gateway)
  const voidInvoice = createVoidInvoiceUseCase(gateway)

  const safeParams = params ?? ref<ListInvoicesParams>({})

  const query = useAsyncData(
    'platform-invoices',
    () => list(safeParams.value),
    { server: false, watch: [safeParams] }
  )

  async function markInvoicePaid(id: string, input: MarkInvoicePaidInput) {
    const result = await markPaid(id, input)
    await query.refresh()
    return result
  }

  async function voidInvoiceAction(id: string, input: VoidInvoiceInput) {
    const result = await voidInvoice(id, input)
    await query.refresh()
    return result
  }

  return {
    ...query,
    markInvoicePaid,
    voidInvoice: voidInvoiceAction
  }
}
