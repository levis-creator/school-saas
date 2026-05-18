<script setup lang="ts">
const { session } = useAuth()

useSeoMeta({
  title: 'Home — Soma Platform Admin'
})

const greetingName = computed(() => {
  const slug = session.value?.roleSlug
  if (!slug) return 'Operator'
  return slug.replace(/_/g, ' ').replace(/\b\w/g, c => c.toUpperCase())
})
</script>

<template>
  <UDashboardPanel id="home">
    <template #header>
      <UDashboardNavbar title="Home">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <div class="flex flex-col gap-6">
        <div>
          <h1 class="text-lg font-semibold text-highlighted">
            Welcome, {{ greetingName }}
          </h1>
          <p class="text-sm text-muted">
            Platform operations overview.
          </p>
        </div>

        <StatsGrid />

        <RecentSchoolsCard />
      </div>
    </template>
  </UDashboardPanel>
</template>
