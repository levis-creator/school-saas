import { describe, expect, it, vi } from 'vitest'
import type { InvoicesGateway } from '../ports'
import { createMarkInvoicePaidUseCase } from '../markInvoicePaidUseCase'
import { MissingInvoiceReasonError } from '~/features/platform-invoices/domain/errors'
import { InvoiceStatus } from '~/features/platform-invoices/domain/types'

function gateway(overrides: Partial<InvoicesGateway> = {}): InvoicesGateway {
  return {
    list: vi.fn(),
    markPaid: vi.fn(),
    void: vi.fn(),
    ...overrides
  }
}

const sample = {
  id: 'inv_1',
  schoolId: 'sch_1',
  schoolName: 'Acme',
  schoolSubdomain: 'acme',
  subscriptionId: 'sub_1',
  tierSlug: 'starter',
  amountKes: 5000,
  billingPeriodStart: '2026-05-01',
  billingPeriodEnd: '2026-06-01',
  dueDate: '2026-05-06',
  status: InvoiceStatus.Paid,
  paidAt: '2026-05-05T10:00:00Z',
  mpesaReceiptNumber: 'BT-1',
  createdAt: '2026-05-01T00:00:00Z'
}

describe('markInvoicePaidUseCase', () => {
  it('rejects empty reason without hitting the gateway', async () => {
    const markPaid = vi.fn().mockResolvedValue(sample)
    const useCase = createMarkInvoicePaidUseCase(gateway({ markPaid }))

    await expect(useCase('inv_1', { reason: '   ' }))
      .rejects.toBeInstanceOf(MissingInvoiceReasonError)
    expect(markPaid).not.toHaveBeenCalled()
  })

  it('trims reason and normalizes empty reference to null', async () => {
    const markPaid = vi.fn().mockResolvedValue(sample)
    const useCase = createMarkInvoicePaidUseCase(gateway({ markPaid }))

    await useCase('inv_1', { reason: '  bank transfer  ', reference: '   ' })

    expect(markPaid).toHaveBeenCalledWith('inv_1', {
      reason: 'bank transfer',
      reference: null
    })
  })

  it('propagates gateway errors', async () => {
    const markPaid = vi.fn().mockRejectedValue(new Error('boom'))
    const useCase = createMarkInvoicePaidUseCase(gateway({ markPaid }))

    await expect(useCase('inv_1', { reason: 'because' }))
      .rejects.toThrow('boom')
  })
})
