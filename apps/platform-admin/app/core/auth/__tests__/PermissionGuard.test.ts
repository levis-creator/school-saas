// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mockNuxtImport, mountSuspended } from '@nuxt/test-utils/runtime'
import { ref, type Ref, h } from 'vue'
import type { PlatformSession } from '~/features/auth/domain/types'
import PermissionGuard from '../PermissionGuard.vue'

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

describe('PermissionGuard', () => {
  it('renders the default slot when access is allowed', async () => {
    sessionRef.value = makeSession({ permissions: ['platform.features.write'] })
    const wrapper = await mountSuspended(PermissionGuard, {
      props: { can: 'platform.features.write' },
      slots: { default: () => h('span', { class: 'allowed-content' }, 'visible') }
    })
    expect(wrapper.find('.allowed-content').exists()).toBe(true)
    expect(wrapper.text()).toContain('visible')
  })

  it('renders nothing when denied and no fallback slot is provided', async () => {
    sessionRef.value = makeSession({ permissions: [] })
    const wrapper = await mountSuspended(PermissionGuard, {
      props: { can: 'platform.features.write' },
      slots: { default: () => h('span', { class: 'allowed-content' }, 'visible') }
    })
    expect(wrapper.find('.allowed-content').exists()).toBe(false)
    expect(wrapper.text()).toBe('')
  })

  it('renders the fallback slot when denied', async () => {
    sessionRef.value = makeSession({ permissions: [] })
    const wrapper = await mountSuspended(PermissionGuard, {
      props: { can: 'platform.features.write' },
      slots: {
        default: () => h('span', 'visible'),
        fallback: () => h('span', { class: 'denied-content' }, 'denied')
      }
    })
    expect(wrapper.find('.denied-content').exists()).toBe(true)
    expect(wrapper.text()).toContain('denied')
  })

  it('exposes the access decision to the fallback slot', async () => {
    sessionRef.value = makeSession({ permissions: [] })
    const wrapper = await mountSuspended(PermissionGuard, {
      props: { can: 'platform.features.write' },
      slots: {
        fallback: ({ reason }: { reason: string | null }) =>
          h('span', { class: 'reason' }, String(reason))
      }
    })
    expect(wrapper.find('.reason').text()).toBe('no-permission')
  })

  it('denies on the feature gate even when the permission is granted', async () => {
    sessionRef.value = makeSession({
      permissions: ['platform.features.write'],
      features: []
    })
    const wrapper = await mountSuspended(PermissionGuard, {
      props: { can: 'platform.features.write', feature: 'feature:reports' },
      slots: {
        default: () => h('span', { class: 'allowed-content' }, 'visible'),
        fallback: ({ reason }: { reason: string | null }) =>
          h('span', { class: 'reason' }, String(reason))
      }
    })
    expect(wrapper.find('.allowed-content').exists()).toBe(false)
    expect(wrapper.find('.reason').text()).toBe('feature-disabled')
  })
})
