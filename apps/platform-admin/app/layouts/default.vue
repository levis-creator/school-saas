<script setup lang="ts">
import type { NavigationMenuItem } from '@nuxt/ui'
import { useCan } from '~/core/auth/useCan'

const open = ref(false)

// Each entry can optionally declare a `permission` — if set, the link is
// hidden when the current operator doesn't hold it. Mirrors the backend
// PlatformPermission policies on each controller so the sidebar only ever
// shows entries the user can actually open. `super_admin` passes `useCan`
// unconditionally (matches the backend short-circuit).
interface NavLink {
  label: string
  icon: string
  to: string
  permission?: string
}

const navLinks: NavLink[] = [
  { label: 'Home', icon: 'i-lucide-house', to: '/' },
  { label: 'Schools', icon: 'i-lucide-school', to: '/schools', permission: 'platform.schools.read' },
  { label: 'Subscriptions', icon: 'i-lucide-credit-card', to: '/subscriptions', permission: 'platform.subscriptions.read' },
  { label: 'Invoices', icon: 'i-lucide-receipt', to: '/invoices', permission: 'platform.invoices.read' },
  { label: 'Subscription tiers', icon: 'i-lucide-layers', to: '/tiers', permission: 'platform.tiers.read' },
  { label: 'Operators', icon: 'i-lucide-shield', to: '/users', permission: 'platform.users.read' },
  { label: 'Roles', icon: 'i-lucide-key-round', to: '/roles', permission: 'platform.roles.read' },
  { label: 'Feature overrides', icon: 'i-lucide-toggle-left', to: '/features', permission: 'platform.features.read' },
  { label: 'Audit log', icon: 'i-lucide-scroll-text', to: '/audit', permission: 'platform.audit.read' },
  { label: 'Announcements', icon: 'i-lucide-megaphone', to: '/announcements', permission: 'platform.content.read' }
]

// `useCan` returns a ref<boolean>; resolve at render time so the sidebar
// re-renders when the session loads (and permissions become known).
const linkPermissions = navLinks.map(l => ({
  link: l,
  canSee: l.permission ? useCan(l.permission) : null
}))

const links = computed<NavigationMenuItem[][]>(() => {
  const visible = linkPermissions
    .filter(({ canSee }) => canSee === null || canSee.value)
    .map(({ link }) => ({
      label: link.label,
      icon: link.icon,
      to: link.to,
      onSelect: () => { open.value = false }
    }))
  return [visible]
})

const { groups: dynamicGroups } = useSearchGroups()

// The search palette wants CommandPaletteItem, the nav menu wants
// NavigationMenuItem. They overlap structurally (label / icon / to), but TS
// rejects passing the strict NavigationMenuItem type through. Re-project
// here with only the fields the palette uses.
const groups = computed(() => [
  {
    id: 'links',
    label: 'Go to',
    items: links.value.flat().map(l => ({
      label: l.label,
      icon: l.icon,
      to: l.to,
      onSelect: l.onSelect
    }))
  },
  ...dynamicGroups.value
])
</script>

<template>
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
        <div class="flex items-center gap-2 px-1.5 py-1">
          <UIcon name="i-lucide-shield-check" class="size-5 text-primary shrink-0" />
          <span v-if="!collapsed" class="text-sm font-semibold text-highlighted">
            Soma Platform
          </span>
        </div>
      </template>

      <template #default="{ collapsed }">
        <UDashboardSearchButton :collapsed="collapsed" class="bg-transparent ring-default" />

        <UNavigationMenu
          :collapsed="collapsed"
          :items="links[0]"
          orientation="vertical"
          tooltip
          popover
        />
        <!-- links[0] is the only group today; computed so the menu re-renders
             as the session resolves and permissions become known. -->
      </template>

      <template #footer="{ collapsed }">
        <UserMenu :collapsed="collapsed" />
      </template>
    </UDashboardSidebar>

    <UDashboardSearch :groups="groups" />

    <slot />
  </UDashboardGroup>
</template>
