// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
  modules: [
    '@nuxt/eslint',
    '@nuxt/ui',
    '@vueuse/nuxt'
  ],

  // Per-feature composables and components are auto-imported the same way
  // they are in platform-admin, so new features under app/features/<name>/
  // expose their composables without explicit imports.
  components: {
    dirs: [
      { path: '~/components', pathPrefix: false },
      // Guard primitives (<PermissionGuard>, <AccessButton>) live under
      // core/auth and are registered globally, matching platform-admin.
      { path: '~/core/auth', pathPrefix: false },
      { path: '~/features', pattern: '**/components/**', pathPrefix: false }
    ]
  },

  imports: {
    dirs: [
      'features/*/composables',
      'features/*/utils',
      // Cross-feature primitives — useApi(), useUpgradeRequired(), useCan(), etc.
      // Auto-imported so any feature gateway / composable can pull them
      // without explicit imports (mirrors the platform-admin convention).
      'core/**'
    ]
  },

  devtools: {
    enabled: true
  },

  css: ['~/assets/css/main.css'],

  // adminApiBase:      platform-admin URL for the impersonation redeem callback.
  //                    Override via NUXT_ADMIN_API_BASE.
  // apiBase:           Soma backend URL for non-tenant-scoped calls / fallback.
  //                    Override via NUXT_API_BASE.
  // apiBaseTemplate:   Soma backend URL with `{subdomain}` placeholder that the
  //                    server replaces with the incoming request's subdomain so
  //                    [SubdomainMatch]-protected backend endpoints see the
  //                    right tenant. Override via NUXT_API_BASE_TEMPLATE.
  // tenancyBaseDomain: Apex domain school subdomains hang off (matches the
  //                    backend's Tenancy:BaseDomain). Override via
  //                    NUXT_TENANCY_BASE_DOMAIN.
  runtimeConfig: {
    adminApiBase: 'http://admin.lvh.me:3001',
    apiBase: 'http://localhost:5000',
    apiBaseTemplate: 'http://{subdomain}.lvh.me:5000',
    tenancyBaseDomain: 'lvh.me'
  },

  routeRules: {
    '/api/**': {
      cors: true
    }
  },

  compatibilityDate: '2024-07-11',

  vite: {
    // Dev server is hit on per-school subdomains (e.g. acme.lvh.me:3000) so
    // we must whitelist the apex domains. A leading dot means "this host and
    // any subdomain of it" in Vite.
    server: {
      allowedHosts: ['.lvh.me', '.soma.co.ke', 'localhost']
    },
    optimizeDeps: {
      include: [
        '@internationalized/date',
        '@unovis/vue',
        'date-fns'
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
