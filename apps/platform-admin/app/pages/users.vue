<script setup lang="ts">
definePageMeta({
  permission: 'platform.users.read'
})

useSeoMeta({
  title: 'Operators — Soma Platform Admin'
})
</script>

<template>
  <UDashboardPanel id="users">
    <template #header>
      <UDashboardNavbar title="Operators" description="Internal platform admin accounts">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <PlatformUsersTable />
    </template>
  </UDashboardPanel>
</template>
