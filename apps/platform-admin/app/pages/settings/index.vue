<script setup lang="ts">
useSeoMeta({
  title: 'Settings — Soma Platform Admin'
})

const isSuperAdmin = useHasRole('super_admin')

// Hangfire dashboard lives on the backend at /hangfire and is itself gated to
// super_admin server-side (per prompt.md §9). We surface the link only for
// super_admin to avoid the surprise of a working-looking button that 403s.
const { public: publicConfig } = useRuntimeConfig()
const hangfireUrl = computed(() => `${publicConfig.apiBase}/hangfire`)
</script>

<template>
  <UDashboardPanel id="settings">
    <template #header>
      <UDashboardNavbar title="Settings">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <section class="flex flex-col gap-4 max-w-2xl">
        <AppPageHeader
          title="Settings"
          description="Operational links and platform-level configuration."
        />

        <UCard v-if="isSuperAdmin">
          <div class="flex items-start justify-between gap-4">
            <div>
              <p class="text-sm font-medium text-highlighted">
                Hangfire dashboard
              </p>
              <p class="text-xs text-muted mt-1">
                Job queue, recurring schedules, retries. Backend-rendered;
                authenticated server-side as super_admin.
              </p>
            </div>
            <UButton
              :to="hangfireUrl"
              target="_blank"
              icon="i-lucide-external-link"
              trailing
              variant="soft"
            >
              Open
            </UButton>
          </div>
        </UCard>

        <UCard>
          <div>
            <p class="text-sm font-medium text-highlighted">
              Feature flags
            </p>
            <p class="text-xs text-muted mt-1">
              Per-tenant feature rollouts will live here once the backend
              feature-flag service ships. Until then, features are tier-bound
              and edited via subscription tiers.
            </p>
          </div>
        </UCard>

        <p v-if="!isSuperAdmin" class="text-xs text-muted">
          Some settings are visible only to super_admin operators.
        </p>
      </section>
    </template>
  </UDashboardPanel>
</template>
