import type {
  InvoicePage,
  InvoiceStatus,
  MarkInvoicePaidInput,
  PlatformInvoice,
  VoidInvoiceInput
} from '~/features/platform-invoices/domain/types'

export interface ListInvoicesParams {
  page?: number
  pageSize?: number
  status?: InvoiceStatus | null
  schoolId?: string | null
  from?: string | null
  to?: string | null
}

export interface InvoicesGateway {
  list(params: ListInvoicesParams): Promise<InvoicePage>
  markPaid(id: string, input: MarkInvoicePaidInput): Promise<PlatformInvoice>
  void(id: string, input: VoidInvoiceInput): Promise<PlatformInvoice>
}
