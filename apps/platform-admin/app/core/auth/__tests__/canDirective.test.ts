// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mockNuxtImport, mountSuspended } from '@nuxt/test-utils/runtime'
import { ref, defineComponent, type Ref } from 'vue'
import type { PlatformSession } from '~/features/auth/domain/types'
import { vCan } from '../canDirective'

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

// Tiny host that uses the raw vCan directive — bypasses the Nuxt plugin's
// global registration so the test validates the directive logic in isolation.
const Host = defineComponent({
  directives: { can: vCan },
  props: { value: { type: [String, Object, null], default: null } as never },
  template: `<button class="target" v-can="value">click</button>`
})

describe('v-can directive', () => {
  it('keeps the element visible when access is allowed', async () => {
    sessionRef.value = makeSession({ permissions: ['platform.features.write'] })
    const wrapper = await mountSuspended(Host, {
      props: { value: 'platform.features.write' }
    })
    const el = wrapper.find('.target').element as HTMLElement
    expect(el.style.display).not.toBe('none')
  })

  it('hides the element when access is denied', async () => {
    sessionRef.value = makeSession({ permissions: [] })
    const wrapper = await mountSuspended(Host, {
      props: { value: 'platform.features.write' }
    })
    const el = wrapper.find('.target').element as HTMLElement
    expect(el.style.display).toBe('none')
  })

  it('hides on feature-disabled even when the permission is granted', async () => {
    sessionRef.value = makeSession({
      permissions: ['platform.features.write'],
      features: []
    })
    const wrapper = await mountSuspended(Host, {
      props: { value: { can: 'platform.features.write', feature: 'feature:reports' } }
    })
    const el = wrapper.find('.target').element as HTMLElement
    expect(el.style.display).toBe('none')
  })

  it('restores the element when the session changes from denied to allowed', async () => {
    sessionRef.value = makeSession({ permissions: [] })
    const wrapper = await mountSuspended(Host, {
      props: { value: 'platform.features.write' }
    })
    const el = wrapper.find('.target').element as HTMLElement
    expect(el.style.display).toBe('none')

    sessionRef.value = makeSession({ permissions: ['platform.features.write'] })
    await wrapper.vm.$nextTick()
    expect(el.style.display).not.toBe('none')
  })
})
