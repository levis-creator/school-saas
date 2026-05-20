<script setup lang="ts">
// Conditional render for blocks gated on permission and/or feature. Two-slot
// shape:
//   - default: rendered when the requirement is satisfied
//   - #fallback (optional): rendered when denied; omit to render nothing
//
// Both slots are scoped with { allowed, reason } for cases that want to
// inspect the decision (e.g. a callout that names the missing permission).
//
// For inline/single-element hiding prefer the v-can directive (terser).
// For an actionable control that should remain visible-but-disabled with a
// tooltip, use AccessButton.

interface Props {
  can?: string
  feature?: string
}

const props = defineProps<Props>()

// props is a reactive proxy — useAccess reads can/feature inside its computed
// and will retrack when either changes.
const decision = useAccess(props)

defineSlots<{
  default?: (props: { allowed: boolean, reason: string | null }) => unknown
  fallback?: (props: { allowed: boolean, reason: string | null }) => unknown
}>()
</script>

<template>
  <slot
    v-if="decision.allowed"
    :allowed="decision.allowed"
    :reason="decision.reason"
  />
  <slot
    v-else
    name="fallback"
    :allowed="decision.allowed"
    :reason="decision.reason"
  />
</template>
