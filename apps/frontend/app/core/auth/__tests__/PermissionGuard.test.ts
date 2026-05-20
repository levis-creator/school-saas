// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mockNuxtImport, mountSuspended } from '@nuxt/test-utils/runtime'
import { ref, type Ref, h } from 'vue'
import type { SchoolSession } from '~/features/auth/domain/types'
import PermissionGuard from '../PermissionGuard.vue'

const sessionRef: Ref<SchoolSession | null> = ref(null)

mockNuxtImport('useSchoolSession', () => {
  return () => ({ data: sessionRef })
})

function makeSession(overrides: Partial<SchoolSession> = {}): SchoolSession {
  return {
    expiresAt: new Date(Date.now() + 15 * 60 * 1000).toISOString(),
    schoolId: 's_1',
    userId: 'u_1',
    roleSlug: 'teacher',
    permissions: [],
    features: [],
    impersonating: false,
    ...overrides
  }
}

describe('PermissionGuard', () => {
  it('renders the default slot when access is allowed', async () => {
    sessionRef.value = makeSession({ permissions: ['students.write'] })
    const wrapper = await mountSuspended(PermissionGuard, {
      props: { can: 'students.write' },
      slots: { default: () => h('span', { class: 'allowed-content' }, 'visible') }
    })
    expect(wrapper.find('.allowed-content').exists()).toBe(true)
    expect(wrapper.text()).toContain('visible')
  })

  it('renders nothing when denied and no fallback slot is provided', async () => {
    sessionRef.value = makeSession({ permissions: [] })
    const wrapper = await mountSuspended(PermissionGuard, {
      props: { can: 'students.write' },
      slots: { default: () => h('span', { class: 'allowed-content' }, 'visible') }
    })
    expect(wrapper.find('.allowed-content').exists()).toBe(false)
    expect(wrapper.text()).toBe('')
  })

  it('renders the fallback slot when denied', async () => {
    sessionRef.value = makeSession({ permissions: [] })
    const wrapper = await mountSuspended(PermissionGuard, {
      props: { can: 'students.write' },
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
      props: { can: 'students.write' },
      slots: {
        fallback: ({ reason }: { reason: string | null }) =>
          h('span', { class: 'reason' }, String(reason))
      }
    })
    expect(wrapper.find('.reason').text()).toBe('no-permission')
  })

  it('denies on the feature gate even when the permission is granted', async () => {
    sessionRef.value = makeSession({
      permissions: ['students.write'],
      features: []
    })
    const wrapper = await mountSuspended(PermissionGuard, {
      props: { can: 'students.write', feature: 'feature:report_cards_pdf' },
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
