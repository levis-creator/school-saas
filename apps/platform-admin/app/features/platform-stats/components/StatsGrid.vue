<script setup lang="ts">
const { data, pending, error, refresh } = usePlatformStats()

const cards = computed(() => {
  const s = data.value
  return [
    { label: 'Total schools', value: s?.totalSchools, icon: 'i-lucide-building-2', hint: 'All registered tenants' },
    { label: 'Active', value: s?.activeSchools, icon: 'i-lucide-circle-check', hint: 'Currently serving traffic' },
    { label: 'Suspended', value: s?.suspendedSchools, icon: 'i-lucide-ban', hint: 'Blocked from sign-in' },
    { label: 'Pending verification', value: s?.pendingVerificationSchools, icon: 'i-lucide-clock', hint: 'Onboarding incomplete' },
    { label: 'Students', value: s?.totalStudents, icon: 'i-lucide-graduation-cap', hint: 'Across all tenants' },
    { label: 'Users', value: s?.totalUsers, icon: 'i-lucide-users', hint: 'Staff + parents + students' }
  ]
})
</script>

<template>
  <section class="flex flex-col gap-3">
    <div class="flex items-center justify-between">
      <h2 class="text-sm font-semibold text-highlighted">
        Platform overview
      </h2>
      <UButton
        size="xs"
        color="neutral"
        variant="ghost"
        icon="i-lucide-refresh-cw"
        :loading="pending"
        @click="refresh()"
      >
        Refresh
      </UButton>
    </div>

    <UAlert
      v-if="error"
      color="error"
      variant="soft"
      icon="i-lucide-circle-alert"
      title="Couldn't load platform stats"
      :description="String(error)"
    />

    <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-3">
      <StatCard
        v-for="card in cards"
        :key="card.label"
        v-bind="card"
        :loading="pending"
      />
    </div>
  </section>
</template>
