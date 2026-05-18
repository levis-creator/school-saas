<script setup lang="ts">
definePageMeta({
  permission: 'platform.roles.read'
})

useSeoMeta({
  title: 'Roles — Soma Platform Admin'
})
</script>

<template>
  <UDashboardPanel id="roles">
    <template #header>
      <UDashboardNavbar title="Roles" description="Platform role permissions">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <PlatformRolesGrid />
    </template>
  </UDashboardPanel>
</template>
