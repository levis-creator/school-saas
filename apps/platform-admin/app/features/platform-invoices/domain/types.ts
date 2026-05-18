// Mirrors backend Soma.Modules.Billing.Entities.BillingInvoiceStatus — serialised
// as an integer by ASP.NET defaults. Order matches the C# enum declaration.
export const InvoiceStatus = {
  Open: 0,
  Paid: 1,
  Overdue: 2,
  Cancelled: 3
} as const

export type InvoiceStatus = typeof InvoiceStatus[keyof typeof InvoiceStatus]

const STATUS_LABELS: Record<InvoiceStatus, string> = {
  [InvoiceStatus.Open]: 'Open',
  [InvoiceStatus.Paid]: 'Paid',
  [InvoiceStatus.Overdue]: 'Overdue',
  [InvoiceStatus.Cancelled]: 'Voided'
}

export function invoiceStatusLabel(status: InvoiceStatus): string {
  return STATUS_LABELS[status] ?? 'Unknown'
}

// Mirrors backend PlatformInvoiceDto. All money is KES; dates that are
// period boundaries serialize as `YYYY-MM-DD` (DateOnly).
export interface PlatformInvoice {
  id: string
  schoolId: string
  schoolName: string
  schoolSubdomain: string
  subscriptionId: string
  tierSlug: string
  amountKes: number
  billingPeriodStart: string
  billingPeriodEnd: string
  dueDate: string
  status: InvoiceStatus
  paidAt: string | null
  mpesaReceiptNumber: string | null
  createdAt: string
}

export interface MarkInvoicePaidInput {
  reason: string
  reference?: string | null
}

export interface VoidInvoiceInput {
  reason: string
}

// Server-paginated response shape.
export interface InvoicePage {
  items: PlatformInvoice[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}
