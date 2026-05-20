<script setup lang="ts">
import { computed } from 'vue'
import { useUpgradeRequired } from '~/features/upgrade-required/composables/useUpgradeRequired'
import { featureLabel } from '~/features/upgrade-required/domain/types'

// Globally-mounted overlay (mount once from app.vue). Renders a frosted
// backdrop over whatever screen the user was on so the locked context stays
// visible behind the prompt — better conversion than a route redirect because
// the user can still see what they would unlock.
const { isOpen, context, close } = useUpgradeRequired()

const feature = computed(() => featureLabel(context.value?.feature ?? null))
const upgradeUrl = computed(() => context.value?.upgradeUrl ?? '/billing/upgrade')
</script>

<template>
  <Teleport to="body">
    <Transition
      enter-active-class="transition duration-200 ease-out"
      enter-from-class="opacity-0"
      enter-to-class="opacity-100"
      leave-active-class="transition duration-150 ease-in"
      leave-from-class="opacity-100"
      leave-to-class="opacity-0"
    >
      <div
        v-if="isOpen"
        class="fixed inset-0 z-50 flex items-center justify-center p-4 bg-default/60 backdrop-blur-md"
        role="dialog"
        aria-modal="true"
        aria-labelledby="upgrade-required-title"
        @click.self="close"
      >
        <div
          class="relative max-w-md w-full bg-default border border-default rounded-xl shadow-2xl p-6 flex flex-col gap-4"
        >
          <button
            type="button"
            class="absolute top-3 right-3 text-muted hover:text-highlighted"
            aria-label="Dismiss"
            @click="close"
          >
            <UIcon name="i-lucide-x" class="size-4" />
          </button>

          <div class="flex items-center gap-3">
            <div class="size-10 rounded-full bg-warning/10 text-warning flex items-center justify-center">
              <UIcon name="i-lucide-lock" class="size-5" />
            </div>
            <div>
              <h2 id="upgrade-required-title" class="text-base font-semibold text-highlighted">
                {{ feature }} requires an upgrade
              </h2>
              <p class="text-sm text-muted">
                It isn't included in your current plan.
              </p>
            </div>
          </div>

          <p class="text-sm text-muted">
            Upgrade to unlock {{ feature.toLowerCase() }} and everything else on a higher tier.
            The change takes effect immediately and is billed pro-rata.
          </p>

          <div class="flex justify-end gap-2 pt-2">
            <UButton color="neutral" variant="ghost" @click="close">
              Not now
            </UButton>
            <UButton
              color="primary"
              :to="upgradeUrl"
              icon="i-lucide-arrow-up-right"
              trailing
              @click="close"
            >
              See upgrade options
            </UButton>
          </div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>
