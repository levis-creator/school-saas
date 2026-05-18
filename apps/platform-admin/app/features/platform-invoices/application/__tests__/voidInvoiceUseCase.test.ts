import { describe, expect, it, vi } from 'vitest'
import type { InvoicesGateway } from '../ports'
import { createVoidInvoiceUseCase } from '../voidInvoiceUseCase'
import { MissingInvoiceReasonError } from '~/features/platform-invoices/domain/errors'

function gateway(overrides: Partial<InvoicesGateway> = {}): InvoicesGateway {
  return {
    list: vi.fn(),
    markPaid: vi.fn(),
    void: vi.fn(),
    ...overrides
  }
}

describe('voidInvoiceUseCase', () => {
  it('rejects empty reason without hitting the gateway', async () => {
    const voidFn = vi.fn()
    const useCase = createVoidInvoiceUseCase(gateway({ void: voidFn }))

    await expect(useCase('inv_1', { reason: '' }))
      .rejects.toBeInstanceOf(MissingInvoiceReasonError)
    expect(voidFn).not.toHaveBeenCalled()
  })

  it('trims and forwards reason', async () => {
    const voidFn = vi.fn().mockResolvedValue({})
    const useCase = createVoidInvoiceUseCase(gateway({ void: voidFn }))

    await useCase('inv_1', { reason: '  duplicate  ' })

    expect(voidFn).toHaveBeenCalledWith('inv_1', { reason: 'duplicate' })
  })
})
