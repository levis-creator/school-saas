<script setup lang="ts">
import { refDebounced } from '@vueuse/core'
import { guardianFullName, type GuardianSearchItem } from '~/features/students/domain/guardian'

const props = defineProps<{
  studentId: string
  // Guardians already linked to this student — hidden from the picker.
  existingIds: string[]
}>()

const open = defineModel<boolean>('open', { default: false })
const emit = defineEmits<{ saved: [] }>()

const { linkExisting, search } = useGuardianMutations()
const toast = useToast()

const queryInput = ref('')
const query = refDebounced(queryInput, 300)
const results = ref<GuardianSearchItem[]>([])
const searching = ref(false)
const selectedId = ref<string | null>(null)
const isPrimaryContact = ref(false)
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

const visibleResults = computed(() =>
  results.value.filter(g => !props.existingIds.includes(g.id)))

watch(open, (value) => {
  if (value) {
    queryInput.value = ''
    results.value = []
    selectedId.value = null
    isPrimaryContact.value = false
    errorMessage.value = null
  }
})

watch(query, async (q) => {
  searching.value = true
  try {
    results.value = await search(q)
  } catch {
    results.value = []
  } finally {
    searching.value = false
  }
})

async function confirm() {
  if (!selectedId.value) return
  submitting.value = true
  errorMessage.value = null
  try {
    await linkExisting(props.studentId, { guardianId: selectedId.value, isPrimaryContact: isPrimaryContact.value })
    toast.add({ title: 'Guardian linked', color: 'success', icon: 'i-lucide-check-circle' })
    open.value = false
    emit('saved')
  } catch (err: unknown) {
    const data = (err as { data?: { detail?: string } })?.data
    errorMessage.value = data?.detail ?? 'Could not link the guardian. Please try again.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    title="Link existing guardian"
    description="Search guardians already on file (e.g. a sibling's parent) and link them to this student."
  >
    <template #body>
      <div class="flex flex-col gap-3">
        <UInput
          v-model="queryInput"
          icon="i-lucide-search"
          placeholder="Search by name or phone"
          :loading="searching"
          class="w-full"
        />

        <div class="max-h-64 overflow-y-auto rounded-md border border-default divide-y divide-default">
          <p v-if="visibleResults.length === 0" class="px-3 py-6 text-center text-sm text-muted">
            {{ queryInput ? 'No matching guardians.' : 'Type to search guardians.' }}
          </p>
          <button
            v-for="g in visibleResults"
            :key="g.id"
            type="button"
            class="flex w-full items-center justify-between gap-3 px-3 py-2 text-start hover:bg-elevated/40"
            :class="selectedId === g.id ? 'bg-elevated/60' : ''"
            @click="selectedId = g.id"
          >
            <span class="min-w-0">
              <span class="block text-sm font-medium text-highlighted truncate">{{ guardianFullName(g) }}</span>
              <span class="block text-xs text-muted">{{ g.phone }}<template v-if="g.relationship"> · {{ g.relationship }}</template></span>
            </span>
            <UIcon v-if="selectedId === g.id" name="i-lucide-check" class="size-4 text-primary shrink-0" />
          </button>
        </div>

        <UCheckbox v-model="isPrimaryContact" label="Set as primary contact" :disabled="submitting" />

        <UAlert
          v-if="errorMessage"
          color="error"
          variant="soft"
          :title="errorMessage"
          icon="i-lucide-circle-alert"
        />
      </div>
    </template>

    <template #footer>
      <div class="flex justify-end gap-2 w-full">
        <UButton
          color="neutral"
          variant="ghost"
          :disabled="submitting"
          @click="open = false"
        >
          Cancel
        </UButton>
        <UButton
          color="primary"
          :loading="submitting"
          :disabled="!selectedId"
          @click="confirm"
        >
          Link guardian
        </UButton>
      </div>
    </template>
  </UModal>
</template>
