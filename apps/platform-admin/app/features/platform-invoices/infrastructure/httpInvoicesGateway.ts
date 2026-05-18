import type { ApiClient } from '~/core/http/types'
import type { InvoicesGateway, ListInvoicesParams } from '~/features/platform-invoices/application/ports'
import type {
  InvoicePage,
  MarkInvoicePaidInput,
  PlatformInvoice,
  VoidInvoiceInput
} from '~/features/platform-invoices/domain/types'

export function createHttpInvoicesGateway(api: ApiClient): InvoicesGateway {
  return {
    async list(params: ListInvoicesParams) {
      return await api<InvoicePage>('/platform/invoices', {
        params: {
          page: params.page,
          pageSize: params.pageSize,
          status: params.status ?? undefined,
          schoolId: params.schoolId ?? undefined,
          from: params.from ?? undefined,
          to: params.to ?? undefined
        }
      })
    },
    async markPaid(id: string, input: MarkInvoicePaidInput) {
      return await api<PlatformInvoice>(`/platform/invoices/${id}/mark-paid`, {
        method: 'POST',
        body: input
      })
    },
    async void(id: string, input: VoidInvoiceInput) {
      return await api<PlatformInvoice>(`/platform/invoices/${id}/void`, {
        method: 'POST',
        body: input
      })
    }
  }
}
