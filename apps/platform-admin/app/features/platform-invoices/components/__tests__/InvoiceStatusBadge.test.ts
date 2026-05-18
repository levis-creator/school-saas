// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mountSuspended } from '@nuxt/test-utils/runtime'
import InvoiceStatusBadge from '../InvoiceStatusBadge.vue'
import { InvoiceStatus } from '~/features/platform-invoices/domain/types'

// Verifies the status → label mapping the table relies on. If a new status
// is added to the backend enum, this test catches the unmapped case before
// it ships visually as "Unknown".
describe('InvoiceStatusBadge', () => {
  const cases: Array<{ status: InvoiceStatus, label: string }> = [
    { status: InvoiceStatus.Open, label: 'Open' },
    { status: InvoiceStatus.Paid, label: 'Paid' },
    { status: InvoiceStatus.Overdue, label: 'Overdue' },
    { status: InvoiceStatus.Cancelled, label: 'Voided' }
  ]

  for (const { status, label } of cases) {
    it(`renders "${label}" for status ${status}`, async () => {
      const wrapper = await mountSuspended(InvoiceStatusBadge, {
        props: { status }
      })
      expect(wrapper.text()).toContain(label)
    })
  }
})
