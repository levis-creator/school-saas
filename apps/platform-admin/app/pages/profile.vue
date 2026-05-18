<script setup lang="ts">
import { PLATFORM_ROLES } from '~/features/platform-users/domain/types'

useSeoMeta({
  title: 'Your profile — Soma Platform Admin'
})

const { data: me, pending, error, refresh } = useMe()

const roleLabel = computed(() => {
  const slug = me.value?.roleSlug
  if (!slug) return '—'
  return PLATFORM_ROLES.find(r => r.slug === slug)?.label ?? slug
})

const fullName = computed(() => {
  if (!me.value) return ''
  return `${me.value.firstName} ${me.value.lastName}`.trim()
})
</script>

<template>
  <UDashboardPanel id="profile">
    <template #header>
      <UDashboardNavbar title="Your profile">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <section class="flex flex-col gap-4 max-w-2xl">
        <AppPageHeader
          title="Your profile"
          description="Read-only summary of your platform operator account."
        />

        <AppLoading v-if="pending && !me" :rows="2" />

        <AppErrorState
          v-else-if="error"
          title="Couldn't load your profile"
          :description="String(error)"
          @retry="refresh()"
        />

        <UCard v-else-if="me">
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-x-6 gap-y-3">
            <div>
              <p class="text-xs uppercase text-muted">
                Name
              </p>
              <p class="text-sm text-highlighted">
                {{ fullName || '—' }}
              </p>
            </div>
            <div>
              <p class="text-xs uppercase text-muted">
                Email
              </p>
              <p class="text-sm text-highlighted">
                {{ me.email }}
              </p>
            </div>
            <div>
              <p class="text-xs uppercase text-muted">
                Role
              </p>
              <p class="text-sm text-highlighted">
                {{ roleLabel }}
              </p>
            </div>
            <div>
              <p class="text-xs uppercase text-muted">
                Permissions
              </p>
              <p class="text-sm text-highlighted">
                {{ me.permissions.length || 'None (role bypass)' }}
              </p>
            </div>
          </div>
        </UCard>

        <p class="text-xs text-muted">
          Changing your password isn't supported in the admin app yet. Contact a super_admin
          if your account needs adjustment.
        </p>
      </section>
    </template>
  </UDashboardPanel>
</template>
