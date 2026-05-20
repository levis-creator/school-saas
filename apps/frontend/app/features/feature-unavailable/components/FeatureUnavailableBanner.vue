<script setup lang="ts">
import { computed } from 'vue'
import { useFeatureUnavailable } from '~/features/feature-unavailable/composables/useFeatureUnavailable'
import { featureLabel } from '~/features/upgrade-required/domain/types'

// Globally-mounted maintenance banner (mount once from app.vue). The 503
// interceptor in useApi() opens this when a platform operator has killed a
// feature. Unlike the upgrade modal, this is non-blocking: a kill is temporary
// and there's nothing the user can do to fix it, so we inform rather than
// interrupt. Pinned to the top of the viewport and dismissible.
const { isOpen, context, close } = useFeatureUnavailable()

const feature = computed(() => featureLabel(context.value?.feature ?? null))
const title = computed(() => `${feature.value} is temporarily unavailable`)
const description = computed(() =>
  context.value?.message?.trim()
  || 'This feature is down for maintenance. Please check back shortly.'
)
</script>

<template>
  <Teleport to="body">
    <Transition
      enter-active-class="transition duration-200 ease-out"
      enter-from-class="opacity-0 -translate-y-2"
      enter-to-class="opacity-100 translate-y-0"
      leave-active-class="transition duration-150 ease-in"
      leave-from-class="opacity-100 translate-y-0"
      leave-to-class="opacity-0 -translate-y-2"
    >
      <div
        v-if="isOpen"
        class="fixed inset-x-0 top-0 z-50 flex justify-center p-4 pointer-events-none"
      >
        <UAlert
          class="max-w-2xl w-full shadow-lg pointer-events-auto"
          color="warning"
          variant="soft"
          icon="i-lucide-wrench"
          :title="title"
          :description="description"
          :close="true"
          role="status"
          @update:open="close"
        />
      </div>
    </Transition>
  </Teleport>
</template>
