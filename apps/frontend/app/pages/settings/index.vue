<script setup lang="ts">
definePageMeta({
  middleware: ['owner-only']
})

useSeoMeta({
  title: 'Settings — Soma'
})

// School-level settings landing. Today there's a single entry; this exists
// as a real page (vs. linking the sidebar straight to /settings/custom-domain)
// so future settings — billing, branding, integrations — slot in without
// reshuffling the nav.
const items = [
  {
    label: 'Custom domain',
    description: 'Host your dashboard on a domain you own.',
    icon: 'i-lucide-globe',
    to: '/settings/custom-domain'
  },
  {
    label: 'Billing & subscription',
    description: 'Manage your tier, features, and invoices.',
    icon: 'i-lucide-credit-card',
    to: '/billing/upgrade'
  }
]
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
      <div class="flex flex-col gap-3 max-w-2xl">
        <NuxtLink
          v-for="item in items"
          :key="item.to"
          :to="item.to"
          class="flex items-start gap-3 p-4 rounded-lg ring ring-default hover:bg-elevated/40 transition"
        >
          <UIcon :name="item.icon" class="size-5 text-primary mt-0.5" />
          <div class="flex-1 min-w-0">
            <p class="text-sm font-medium text-highlighted">
              {{ item.label }}
            </p>
            <p class="text-sm text-muted">
              {{ item.description }}
            </p>
          </div>
          <UIcon name="i-lucide-chevron-right" class="size-4 text-dimmed mt-1" />
        </NuxtLink>
      </div>
    </template>
  </UDashboardPanel>
</template>
