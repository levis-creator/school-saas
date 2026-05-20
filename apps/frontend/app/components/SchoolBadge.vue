<script setup lang="ts">
defineProps<{
  collapsed?: boolean
}>()

const { data: session } = useSchoolSession()

// We don't currently have the school's display name in the session — only
// its ID. Until /me (or a sibling endpoint) returns it, derive a friendly
// short label from the active subdomain via the browser URL. This is purely
// cosmetic; the server already knows which school every request belongs to.
const subdomain = computed(() => {
  if (!import.meta.client) return ''
  const host = window.location.hostname
  const first = host.split('.')[0] ?? ''
  return first === 'localhost' ? 'School' : first
})

const display = computed(() => subdomain.value || 'School')
</script>

<template>
  <div class="flex items-center gap-2 px-2 py-2 rounded-md bg-elevated/40">
    <UIcon name="i-lucide-school" class="size-5 text-primary shrink-0" />
    <div v-if="!collapsed" class="min-w-0">
      <p class="text-sm font-medium text-highlighted truncate capitalize">
        {{ display }}
      </p>
      <p v-if="session?.impersonating" class="text-xs text-warning truncate">
        Impersonating
      </p>
    </div>
  </div>
</template>
