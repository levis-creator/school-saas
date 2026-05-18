<script setup lang="ts">
definePageMeta({
  permission: 'platform.audit.read'
})

useSeoMeta({
  title: 'Audit log — Soma Platform Admin'
})
</script>

<template>
  <UDashboardPanel id="audit">
    <template #header>
      <UDashboardNavbar title="Audit log" description="Cross-tenant activity feed for support and compliance">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <AuditLogTable />
    </template>
  </UDashboardPanel>
</template>
