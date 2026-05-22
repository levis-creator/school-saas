<script setup lang="ts">
import type { CommandPaletteItem, NavigationMenuItem } from '@nuxt/ui'

const open = ref(false)

// Settings is owner-scoped — surface it in the nav only for school_owner so
// non-owner roles don't see entries that would 403 on click.
const isOwner = useHasRole('school_owner')

// Module nav entries are gated on the feature + read permission so a role that
// would 403/402 on click never sees the link. Each new module appends here.
// Students uses the any-read-scope check (students.read / .own / .children) so
// scoped parent/student roles get the link too — matching the page gate.
const canStudents = useStudentsReadAccess()

const primaryLinks = computed<NavigationMenuItem[]>(() => [{
  label: 'Home',
  icon: 'i-lucide-house',
  to: '/',
  onSelect: () => {
    open.value = false
  }
}, ...(canStudents.value.allowed
  ? [{
      label: 'Students',
      icon: 'i-lucide-users',
      to: '/students',
      onSelect: () => {
        open.value = false
      }
    }]
  : []), ...(isOwner.value
  ? [{
      label: 'Settings',
      icon: 'i-lucide-settings',
      to: '/settings',
      onSelect: () => {
        open.value = false
      }
    }]
  : [])])

const secondaryLinks: NavigationMenuItem[] = [{
  label: 'Help',
  icon: 'i-lucide-life-buoy',
  to: 'https://soma.co.ke/help',
  target: '_blank'
}]

const groups = computed(() => [{
  id: 'links',
  label: 'Go to',
  items: [...primaryLinks.value, ...secondaryLinks].map(toCommandItem)
}])

function toCommandItem(link: NavigationMenuItem): CommandPaletteItem {
  return {
    label: typeof link.label === 'string' ? link.label : '',
    icon: typeof link.icon === 'string' ? link.icon : undefined,
    to: link.to,
    target: link.target,
    onSelect: link.onSelect
  }
}

// Activate the global shortcut registry.
useDashboard()
</script>

<template>
  <SystemAnnouncementsBanner />
  <ImpersonationBanner />
  <UDashboardGroup unit="rem">
    <UDashboardSidebar
      id="default"
      v-model:open="open"
      collapsible
      resizable
      class="bg-elevated/25"
      :ui="{ footer: 'lg:border-t lg:border-default' }"
    >
      <template #header="{ collapsed }">
        <SchoolBadge :collapsed="collapsed" />
      </template>

      <template #default="{ collapsed }">
        <UDashboardSearchButton :collapsed="collapsed" class="bg-transparent ring-default" />

        <UNavigationMenu
          :collapsed="collapsed"
          :items="primaryLinks"
          orientation="vertical"
          tooltip
          popover
        />

        <UNavigationMenu
          :collapsed="collapsed"
          :items="secondaryLinks"
          orientation="vertical"
          tooltip
          class="mt-auto"
        />
      </template>

      <template #footer="{ collapsed }">
        <UserMenu :collapsed="collapsed" />
      </template>
    </UDashboardSidebar>

    <UDashboardSearch :groups="groups" />

    <slot />
  </UDashboardGroup>
</template>
