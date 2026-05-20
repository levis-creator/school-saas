// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'

// Module-level singleton store — state persists across these cases by design,
// so the sequence below is deliberately ordered (open → dedup → close → reopen).
const { useFeatureUnavailable } = await import('../useFeatureUnavailable')

describe('useFeatureUnavailable', () => {
  it('opens with the supplied context', () => {
    const store = useFeatureUnavailable()
    store.open({ feature: 'feature:report_cards_pdf', message: 'Down for maintenance.' })
    expect(store.isOpen.value).toBe(true)
    expect(store.context.value).toEqual({
      feature: 'feature:report_cards_pdf',
      message: 'Down for maintenance.'
    })
  })

  it('debounces a rapid second open while already open (keeps the first context)', () => {
    const store = useFeatureUnavailable()
    store.open({ feature: 'feature:bulk_sms', message: 'Different message.' })
    // Still showing the first banner's context — the burst was suppressed.
    expect(store.context.value?.feature).toBe('feature:report_cards_pdf')
  })

  it('closes the banner', () => {
    const store = useFeatureUnavailable()
    store.close()
    expect(store.isOpen.value).toBe(false)
  })

  it('opens again after being closed', () => {
    const store = useFeatureUnavailable()
    store.open({ feature: 'feature:whatsapp', message: null })
    expect(store.isOpen.value).toBe(true)
    expect(store.context.value).toEqual({ feature: 'feature:whatsapp', message: null })
  })
})
