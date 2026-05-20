// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
  modules: [
    '@nuxt/eslint',
    '@nuxt/ui',
    '@vueuse/nuxt'
  ],

  components: {
    dirs: [
      { path: '~/components', pathPrefix: false },
      { path: '~/core/ui', pathPrefix: false },
      { path: '~/core/auth', pathPrefix: false },
      { path: '~/features', pattern: '**/components/**', pathPrefix: false }
    ]
  },

  // Feature-based architecture: each feature owns its composables/types/components
  // under app/features/<name>/. These dirs extend the auto-import surface so
  // feature code stays callable without explicit imports — matching the Nuxt idiom.
  imports: {
    dirs: [
      'features/*/composables',
      'features/*/utils',
      'core/**'
    ]
  },

  devtools: {
    enabled: true
  },

  css: ['~/assets/css/main.css'],

  // Override at runtime via NUXT_API_BASE / NUXT_PUBLIC_API_BASE env vars.
  runtimeConfig: {
    apiBase: 'http://localhost:5000',
    // HMAC secret for impersonation handoff tickets. MUST be overridden in
    // production via NUXT_IMPERSONATION_TICKET_SECRET. The dev default is fine
    // for local work but anyone with the source can forge tickets — this is
    // explicitly NOT a production-grade default.
    impersonationTicketSecret: 'dev-impersonation-ticket-secret-change-me',
    // URL template for the school subdomain handoff. {subdomain} is replaced
    // with the resolved school's subdomain. Override in prod / staging via
    // NUXT_SCHOOL_URL_TEMPLATE (e.g. 'https://{subdomain}.soma.co.ke').
    schoolUrlTemplate: 'http://{subdomain}.lvh.me:3000',
    public: {
      apiBase: 'http://localhost:5000'
    }
  },

  routeRules: {
    '/api/**': {
      cors: true
    }
  },

  compatibilityDate: '2024-07-11',

  vite: {
    optimizeDeps: {
      include: [
        '@internationalized/date',
        '@unovis/vue',
        'date-fns',
        'zod'
      ]
    }
  },

  eslint: {
    config: {
      stylistic: {
        commaDangle: 'never',
        braceStyle: '1tbs'
      }
    }
  },

  fonts: {
    providers: {
      google: false,
      googleicons: false
    }
  }
})
