// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mountSuspended } from '@nuxt/test-utils/runtime'
import SchoolSubscriptionCard from '../SchoolSubscriptionCard.vue'
import { SubscriptionStatus, type PlatformSubscription } from '~/features/platform-subscriptions/domain/types'

function sub(overrides: Partial<PlatformSubscription> = {}): PlatformSubscription {
  return {
    id: 'sub_1',
    schoolId: 'sch_1',
    schoolSubdomain: 'kilimani',
    schoolName: 'Kilimani Demo',
    tierSlug: 'growth',
    tierName: 'Growth',
    monthlyPriceKes: 9000,
    status: SubscriptionStatus.Active,
    startedAt: '2026-05-01T00:00:00Z',
    currentPeriodEndsAt: '2026-06-01T00:00:00Z',
    cancelledAt: null,
    openInvoicesCount: 2,
    ...overrides
  }
}

describe('SchoolSubscriptionCard', () => {
  it('renders tier name, slug and KES-formatted price', async () => {
    const wrapper = await mountSuspended(SchoolSubscriptionCard, {
      props: { subscription: sub(), canManage: true }
    })
    const text = wrapper.text()
    expect(text).toContain('Growth')
    expect(text).toContain('growth')
    // Intl.NumberFormat for en-KE renders the symbol as "Ksh" / "KSh" depending
    // on the runtime's ICU data; accept either.
    expect(text).toMatch(/(Ksh|KSh|KES)\s?9,000/)
    expect(text).toContain('/ month')
  })

  it('shows the open-invoices count', async () => {
    const wrapper = await mountSuspended(SchoolSubscriptionCard, {
      props: { subscription: sub({ openInvoicesCount: 5 }), canManage: true }
    })
    expect(wrapper.text()).toContain('Open invoices')
    expect(wrapper.text()).toContain('5')
  })

  it('emits changeTier when the Change tier button is clicked', async () => {
    const wrapper = await mountSuspended(SchoolSubscriptionCard, {
      props: { subscription: sub(), canManage: true }
    })
    const changeBtn = wrapper.findAll('button').find(b => b.text().includes('Change tier'))
    expect(changeBtn).toBeDefined()
    await changeBtn!.trigger('click')
    expect(wrapper.emitted('changeTier')).toHaveLength(1)
  })

  it('emits cancel when the Cancel subscription button is clicked', async () => {
    const wrapper = await mountSuspended(SchoolSubscriptionCard, {
      props: { subscription: sub(), canManage: true }
    })
    const cancelBtn = wrapper.findAll('button').find(b => b.text().includes('Cancel subscription'))
    expect(cancelBtn).toBeDefined()
    await cancelBtn!.trigger('click')
    expect(wrapper.emitted('cancel')).toHaveLength(1)
  })

  it('hides the footer actions when canManage is false', async () => {
    const wrapper = await mountSuspended(SchoolSubscriptionCard, {
      props: { subscription: sub(), canManage: false }
    })
    const hasChange = wrapper.findAll('button').some(b => b.text().includes('Change tier'))
    const hasCancel = wrapper.findAll('button').some(b => b.text().includes('Cancel subscription'))
    expect(hasChange).toBe(false)
    expect(hasCancel).toBe(false)
  })
})
