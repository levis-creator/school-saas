<script setup lang="ts">
import type { PlatformSchool } from '~/features/platform-schools/domain/types'

// Searchable school dropdown — emits the school UUID (or null when cleared)
// so callers can drop it straight into a filter that expects `schoolId`.
const modelValue = defineModel<string | null>({ default: null })

defineProps<{
  placeholder?: string
}>()

const lookup = useSchoolsLookup()

const options = ref<PlatformSchool[]>([])
const loading = ref(false)
let debounce: ReturnType<typeof setTimeout> | undefined

// Cache the selected school so the input shows its subdomain even after the
// search term has cleared the options list.
const selectedSchool = ref<PlatformSchool | null>(null)

async function search(term: string) {
  clearTimeout(debounce)
  await new Promise<void>((resolve) => {
    debounce = setTimeout(resolve, 200)
  })
  loading.value = true
  try {
    options.value = await lookup(term)
  } finally {
    loading.value = false
  }
}

// Initial load on mount so the dropdown isn't empty when opened with no query.
onMounted(() => search(''))

const items = computed(() => options.value.map(s => ({
  label: s.subdomain,
  description: s.name,
  value: s.id
})))

const display = computed(() => {
  if (!modelValue.value) return ''
  return selectedSchool.value?.subdomain ?? modelValue.value.slice(0, 8)
})

function onSelect(value: string | null) {
  modelValue.value = value
  selectedSchool.value = options.value.find(s => s.id === value) ?? null
}

function onClear() {
  modelValue.value = null
  selectedSchool.value = null
}
</script>

<template>
  <USelectMenu
    :model-value="modelValue ?? undefined"
    :items="items"
    :placeholder="placeholder ?? 'Any school'"
    value-key="value"
    searchable
    :loading="loading"
    :search-input="{ placeholder: 'Search subdomain or name…', icon: 'i-lucide-search' }"
    @update:model-value="onSelect"
    @update:search-term="search"
  >
    <template #default>
      <div class="flex items-center gap-2 w-full">
        <UIcon name="i-lucide-building-2" class="size-4 text-muted shrink-0" />
        <span v-if="display" class="truncate">{{ display }}</span>
        <span v-else class="text-muted">{{ placeholder ?? 'Any school' }}</span>
        <UButton
          v-if="modelValue"
          size="xs"
          color="neutral"
          variant="ghost"
          icon="i-lucide-x"
          class="ml-auto"
          @click.stop="onClear"
        />
      </div>
    </template>
  </USelectMenu>
</template>
