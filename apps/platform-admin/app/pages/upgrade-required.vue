<script setup lang="ts">
// Backend can return 402 with an X-Upgrade-Feature header when a school
// attempts to use a feature its tier doesn't include. The platform admin
// rarely hits this — most platform endpoints are tier-agnostic — but the
// page exists so any code path that does encounter it has somewhere
// coherent to land.
useSeoMeta({
  title: 'Upgrade required — Soma Platform Admin'
})

const route = useRoute()
const feature = computed(() => {
  const v = route.query.feature
  return typeof v === 'string' ? v : null
})
</script>

<template>
  <UDashboardPanel id="upgrade-required">
    <template #header>
      <UDashboardNavbar title="Upgrade required">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <div class="max-w-md mx-auto py-12 flex flex-col items-center text-center gap-4">
        <UIcon name="i-lucide-lock" class="size-10 text-warning" />
        <div>
          <h1 class="text-lg font-semibold text-highlighted">
            That feature isn't on the current tier
          </h1>
          <p class="text-sm text-muted mt-1">
            <template v-if="feature">
              <code class="text-xs">{{ feature }}</code> requires a higher subscription tier.
            </template>
            <template v-else>
              The action you tried requires a feature the school's tier doesn't include.
            </template>
            Switch the school to a tier that includes it from the school detail page,
            or contact the school owner to upgrade.
          </p>
        </div>
        <div class="flex items-center gap-2">
          <UButton to="/schools" variant="soft">
            Back to schools
          </UButton>
          <UButton to="/" color="neutral" variant="ghost">
            Home
          </UButton>
        </div>
      </div>
    </template>
  </UDashboardPanel>
</template>
