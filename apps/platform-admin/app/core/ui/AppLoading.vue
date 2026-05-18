<script setup lang="ts">
withDefaults(defineProps<{
  rows?: number
}>(), {
  rows: 3
})
</script>

<template>
  <div class="flex flex-col gap-2 p-4">
    <USkeleton v-for="i in rows" :key="i" class="h-10" />
  </div>
</template>
