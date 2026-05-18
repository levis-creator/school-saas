import type { InvoicesGateway, ListInvoicesParams } from '~/features/platform-invoices/application/ports'
import type { InvoicePage } from '~/features/platform-invoices/domain/types'

export type ListInvoicesUseCase = (params?: ListInvoicesParams) => Promise<InvoicePage>

export function createListInvoicesUseCase(gateway: InvoicesGateway): ListInvoicesUseCase {
  return (params = {}) => gateway.list(params)
}
