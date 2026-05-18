// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mountSuspended } from '@nuxt/test-utils/runtime'
import SubdomainAvailabilityBadge from '../SubdomainAvailabilityBadge.vue'
import { SubdomainAvailabilityReason } from '~/features/platform-schools/domain/types'

describe('SubdomainAvailabilityBadge', () => {
  it('renders nothing when no availability and not checking', async () => {
    const wrapper = await mountSuspended(SubdomainAvailabilityBadge, {
      props: { availability: null, checking: false }
    })
    expect(wrapper.text()).toBe('')
  })

  it('renders a checking badge while a request is in flight', async () => {
    const wrapper = await mountSuspended(SubdomainAvailabilityBadge, {
      props: { availability: null, checking: true }
    })
    expect(wrapper.text()).toContain('Checking')
  })

  it('shows "Available" for an available subdomain', async () => {
    const wrapper = await mountSuspended(SubdomainAvailabilityBadge, {
      props: {
        availability: { subdomain: 'acme', available: true, reason: SubdomainAvailabilityReason.Available },
        checking: false
      }
    })
    expect(wrapper.text()).toContain('Available')
  })

  it('shows "Already taken" for taken subdomains', async () => {
    const wrapper = await mountSuspended(SubdomainAvailabilityBadge, {
      props: {
        availability: { subdomain: 'kilimani', available: false, reason: SubdomainAvailabilityReason.Taken },
        checking: false
      }
    })
    expect(wrapper.text()).toContain('Already taken')
  })

  it('shows "Reserved" for reserved subdomains', async () => {
    const wrapper = await mountSuspended(SubdomainAvailabilityBadge, {
      props: {
        availability: { subdomain: 'admin', available: false, reason: SubdomainAvailabilityReason.Reserved },
        checking: false
      }
    })
    expect(wrapper.text()).toContain('Reserved')
  })

  it('shows "Invalid format" for malformed subdomains', async () => {
    const wrapper = await mountSuspended(SubdomainAvailabilityBadge, {
      props: {
        availability: { subdomain: 'Bad!', available: false, reason: SubdomainAvailabilityReason.InvalidFormat },
        checking: false
      }
    })
    expect(wrapper.text()).toContain('Invalid format')
  })
})
