<script setup lang="ts">
useSeoMeta({
  title: 'Forbidden — Soma Platform Admin'
})
</script>

<template>
  <UDashboardPanel id="forbidden">
    <template #header>
      <UDashboardNavbar title="Forbidden">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <div class="max-w-md mx-auto py-12 flex flex-col items-center text-center gap-4">
        <UIcon name="i-lucide-shield-off" class="size-10 text-error" />
        <div>
          <h1 class="text-lg font-semibold text-highlighted">
            You don't have permission for that
          </h1>
          <p class="text-sm text-muted mt-1">
            Your role doesn't include the permission required for this page.
            If you think this is wrong, ask a super_admin to review your role.
          </p>
        </div>
        <UButton to="/" variant="soft">
          Back to home
        </UButton>
      </div>
    </template>
  </UDashboardPanel>
</template>
