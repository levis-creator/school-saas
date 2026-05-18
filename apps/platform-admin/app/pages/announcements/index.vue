<script setup lang="ts">
import type { Announcement } from '~/features/platform-announcements/domain/types'
import type { AnnouncementInput, ListAnnouncementsParams } from '~/features/platform-announcements/application/ports'

definePageMeta({
  permission: 'platform.content.read'
})

useSeoMeta({
  title: 'Announcements — Soma Platform Admin'
})

const params = ref<ListAnnouncementsParams>({})
const {
  data,
  pending,
  error,
  refresh,
  createAnnouncement,
  updateAnnouncement,
  deleteAnnouncement
} = usePlatformAnnouncements(params)

const canWrite = useCan('platform.content.write')

const rows = computed(() => data.value ?? [])

const showForm = ref(false)
const editing = ref<Announcement | null>(null)
const deletingId = ref<string | null>(null)

function openCreate() {
  editing.value = null
  showForm.value = true
}

function openEdit(row: Announcement) {
  editing.value = row
  showForm.value = true
}

async function onSubmit(input: AnnouncementInput) {
  if (editing.value) {
    await updateAnnouncement(editing.value.id, input)
  } else {
    await createAnnouncement(input)
  }
}

const toast = useToast()

async function onDelete(row: Announcement) {
  if (!confirm(`Delete this ${row.severity.toLowerCase()} announcement?\n\n"${row.message.slice(0, 80)}${row.message.length > 80 ? '…' : ''}"`)) {
    return
  }
  deletingId.value = row.id
  try {
    await deleteAnnouncement(row.id)
    toast.add({ title: 'Announcement deleted', color: 'success', icon: 'i-lucide-check-circle' })
  } catch (err: unknown) {
    const status = (err as { statusCode?: number })?.statusCode
    const message = status === 404
      ? 'Already deleted by someone else.'
      : status === 403
        ? 'You don\'t have permission to delete announcements.'
        : 'Delete failed. Please try again.'
    toast.add({ title: 'Delete failed', description: message, color: 'error', icon: 'i-lucide-circle-alert' })
  } finally {
    deletingId.value = null
  }
}
</script>

<template>
  <UDashboardPanel id="announcements">
    <template #header>
      <UDashboardNavbar title="Announcements">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <section class="flex flex-col gap-4">
        <AppPageHeader
          title="System announcements"
          description="Banners shown at the top of school dashboards and the admin app. Schedule, target an audience, and pull instantly."
        >
          <template #actions>
            <UButton
              v-if="canWrite"
              size="sm"
              icon="i-lucide-plus"
              @click="openCreate"
            >
              New announcement
            </UButton>
          </template>
        </AppPageHeader>

        <AppErrorState
          v-if="error"
          title="Couldn't load announcements"
          :description="String(error)"
          @retry="refresh()"
        />

        <AnnouncementsTable
          :rows="rows"
          :pending="pending"
          :can-write="canWrite"
          :busy-id="deletingId"
          @edit="openEdit"
          @delete="onDelete"
        />

        <AnnouncementFormDialog
          v-model:open="showForm"
          :editing="editing"
          :on-submit-form="onSubmit"
        />
      </section>
    </template>
  </UDashboardPanel>
</template>
