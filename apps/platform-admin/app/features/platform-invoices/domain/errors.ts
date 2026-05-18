export class MissingInvoiceReasonError extends Error {
  constructor(action: 'mark-paid' | 'void') {
    super(`A reason is required to ${action} an invoice.`)
    this.name = 'MissingInvoiceReasonError'
  }
}
