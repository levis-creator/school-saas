import type { InvoicesGateway } from '~/features/platform-invoices/application/ports'
import type { PlatformInvoice, VoidInvoiceInput } from '~/features/platform-invoices/domain/types'
import { MissingInvoiceReasonError } from '~/features/platform-invoices/domain/errors'

export type VoidInvoiceUseCase = (id: string, input: VoidInvoiceInput) => Promise<PlatformInvoice>

export function createVoidInvoiceUseCase(gateway: InvoicesGateway): VoidInvoiceUseCase {
  return async (id, input) => {
    if (!input.reason || input.reason.trim().length === 0) {
      throw new MissingInvoiceReasonError('void')
    }
    return await gateway.void(id, { reason: input.reason.trim() })
  }
}
