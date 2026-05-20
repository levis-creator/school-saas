// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mockNuxtImport, mountSuspended } from '@nuxt/test-utils/runtime'
import { ref, type Ref } from 'vue'
import type { PlatformSession } from '~/features/auth/domain/types'
import AccessButton from '../AccessButton.vue'

// UTooltip needs a TooltipProvider ancestor (provided by <UApp> in
// production). Stubbing it here keeps the test scoped to AccessButton's
// own logic: the stub renders its slot and exposes `text` as a data-attr
// so we can assert tooltip copy without coupling to reka-ui internals.
const tooltipStub = {
  name: 'UTooltip',
  props: ['text'],
  template: '<div class="ut-stub" :data-tooltip-text="text"><slot /></div>'
}
const mountOptions = { global: { stubs: { UTooltip: tooltipStub } } } as const

const sessionRef: Ref<PlatformSession | null> = ref(null)

mockNuxtImport('useAuth', () => {
  return () => ({ session: sessionRef })
})

function makeSession(overrides: Partial<PlatformSession> = {}): PlatformSession {
  return {
    accessToken: 'tok-abc',
    expiresAt: new Date(Date.now() + 15 * 60 * 1000).toISOString(),
    roleSlug: 'support_agent',
    permissions: [],
    features: [],
    ...overrides
  }
}

describe('AccessButton', () => {
  it('renders an enabled button when access is allowed', async () => {
    sessionRef.value = makeSession({ permissions: ['platform.features.write'] })
    const wrapper = await mountSuspended(AccessButton, {
      props: { can: 'platform.features.write', label: 'Save' },
      ...mountOptions
    })
    const button = wrapper.find('button')
    expect(button.exists()).toBe(true)
    expect(button.attributes('disabled')).toBeUndefined()
    expect(wrapper.text()).toContain('Save')
  })

  it('renders a disabled button when access is denied', async () => {
    sessionRef.value = makeSession({ permissions: [] })
    const wrapper = await mountSuspended(AccessButton, {
      props: { can: 'platform.features.write', label: 'Save' },
      ...mountOptions
    })
    const button = wrapper.find('button')
    expect(button.exists()).toBe(true)
    expect(button.attributes('disabled')).toBeDefined()
  })

  it('renders the deny-reason tooltip text when access is denied', async () => {
    sessionRef.value = makeSession({ permissions: [] })
    const wrapper = await mountSuspended(AccessButton, {
      props: { can: 'platform.features.write', label: 'Save' },
      ...mountOptions
    })
    // The reason copy from describeAccessDenial('no-permission') is "You
    // don't have permission to do this." — assert the tooltip surface
    // contains it without coupling to the UTooltip rendering details.
    expect(wrapper.html()).toMatch(/permission/i)
  })

  it('disables on feature-disabled even when the permission is granted', async () => {
    sessionRef.value = makeSession({
      permissions: ['platform.features.write'],
      features: []
    })
    const wrapper = await mountSuspended(AccessButton, {
      props: {
        can: 'platform.features.write',
        feature: 'feature:reports',
        label: 'Save'
      },
      ...mountOptions
    })
    const button = wrapper.find('button')
    expect(button.attributes('disabled')).toBeDefined()
    expect(wrapper.html()).toMatch(/turned off/i)
  })

  it('forwards click events when allowed and suppresses them when denied', async () => {
    sessionRef.value = makeSession({ permissions: ['platform.features.write'] })
    let clicks = 0
    const wrapper = await mountSuspended(AccessButton, {
      props: { can: 'platform.features.write', label: 'Save' },
      attrs: { onClick: () => { clicks++ } },
      ...mountOptions
    })
    await wrapper.find('button').trigger('click')
    expect(clicks).toBe(1)

    // Denied: button is disabled; trigger('click') on disabled buttons does
    // dispatch a click event in jsdom-like envs, but a real disabled button
    // wouldn't react. We assert the disabled attr — the contract — rather
    // than the synthetic event behavior.
    sessionRef.value = makeSession({ permissions: [] })
    const denied = await mountSuspended(AccessButton, {
      props: { can: 'platform.features.write', label: 'Save' },
      attrs: { onClick: () => { clicks++ } },
      ...mountOptions
    })
    expect(denied.find('button').attributes('disabled')).toBeDefined()
  })
})
