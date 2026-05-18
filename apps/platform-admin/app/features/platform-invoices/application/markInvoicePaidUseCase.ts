import type { InvoicesGateway } from '~/features/platform-invoices/application/ports'
import type { MarkInvoicePaidInput, PlatformInvoice } from '~/features/platform-invoices/domain/types'
import { MissingInvoiceReasonError } from '~/features/platform-invoices/domain/errors'

export type MarkInvoicePaidUseCase = (id: string, input: MarkInvoicePaidInput) => Promise<PlatformInvoice>

export function createMarkInvoicePaidUseCase(gateway: InvoicesGateway): MarkInvoicePaidUseCase {
  return async (id, input) => {
    if (!input.reason || input.reason.trim().length === 0) {
      throw new MissingInvoiceReasonError('mark-paid')
    }
    return await gateway.markPaid(id, {
      reason: input.reason.trim(),
      reference: input.reference?.trim() || null
    })
  }
}
