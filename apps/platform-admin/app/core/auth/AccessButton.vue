<script setup lang="ts">
// Action-level guard: a UButton that stays visible when access is denied
// but is rendered disabled with a tooltip explaining *why*. Surface the
// difference between "you can't see this control" (use v-can or
// <PermissionGuard>) and "you can see it but it's unavailable to you" (this).
//
// Forwards every other UButton attr (label, icon, color, size, click, etc.)
// via v-bind="$attrs". Default slot also passes through.
//
// Limitations:
//   - Only the deny reason is shown in the tooltip. If you also want an
//     informational tooltip on an *allowed* button, wrap your own UTooltip
//     around AccessButton.
//   - The `disabled` attr from the caller is honored on the allowed branch
//     and overridden to true on the denied branch.

interface Props {
  can?: string
  feature?: string
}

const props = defineProps<Props>()

defineOptions({ inheritAttrs: false })

const decision = useAccess(props)
const denied = computed(() => !decision.value.allowed)
const tooltipText = computed(() => {
  const reason = decision.value.reason
  return reason ? describeAccessDenial(reason) : ''
})
</script>

<template>
  <UTooltip v-if="denied" :text="tooltipText">
    <UButton v-bind="$attrs" disabled>
      <slot />
    </UButton>
  </UTooltip>
  <UButton v-else v-bind="$attrs">
    <slot />
  </UButton>
</template>
