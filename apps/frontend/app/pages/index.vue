<script setup lang="ts">
const { data: session } = useSchoolSession()

useSeoMeta({
  title: 'Home — Soma'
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
        <UCard>
          <template #header>
            <div class="flex items-center gap-3">
              <UIcon name="i-lucide-sparkles" class="size-5 text-primary" />
              <h2 class="text-base font-semibold text-highlighted">
                Welcome to Soma
              </h2>
            </div>
          </template>

          <div class="space-y-3 text-sm">
            <p class="text-default">
              You're signed in
              <span v-if="session?.roleSlug" class="text-muted">
                as <span class="font-medium capitalize">{{ session.roleSlug.replace(/_/g, ' ') }}</span>.
              </span>
            </p>
            <p class="text-muted">
              The student, attendance, fees and communications modules are coming
              next. Each will appear in the sidebar as it ships.
            </p>
          </div>
        </UCard>

        <UCard variant="subtle">
          <template #header>
            <h3 class="text-sm font-medium text-highlighted">
              What you can do right now
            </h3>
          </template>
          <ul class="text-sm text-muted space-y-2 list-disc pl-5">
            <li>Review pinned system announcements at the top of the page.</li>
            <li>Switch the theme from the account menu in the sidebar footer.</li>
            <li>Sign out and back in to confirm your access.</li>
          </ul>
        </UCard>
      </div>
    </template>
  </UDashboardPanel>
</template>
