<script setup lang="ts">
useSeoMeta({
  title: 'Not found — Soma Platform Admin'
})
</script>

<template>
  <UDashboardPanel id="not-found">
    <template #header>
      <UDashboardNavbar title="Not found">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <div class="max-w-md mx-auto py-12 flex flex-col items-center text-center gap-4">
        <UIcon name="i-lucide-circle-help" class="size-10 text-muted" />
        <div>
          <h1 class="text-lg font-semibold text-highlighted">
            That page doesn't exist
          </h1>
          <p class="text-sm text-muted mt-1">
            The link might be stale, or the record may have been removed.
          </p>
        </div>
        <UButton to="/" variant="soft">
          Back to home
        </UButton>
      </div>
    </template>
  </UDashboardPanel>
</template>
