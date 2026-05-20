import { defineVitestConfig } from '@nuxt/test-utils/config'

export default defineVitestConfig({
  test: {
    // Default to node for pure unit tests (domain + application use cases).
    // Integration tests that touch Nuxt composables opt in via:
    //   // @vitest-environment nuxt
    environment: 'node',
    environmentOptions: {
      nuxt: {
        domEnvironment: 'happy-dom'
      }
    }
  }
})
