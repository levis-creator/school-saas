<script setup lang="ts">
// Side-by-side JSON diff with key-level highlighting. Walks the object tree;
// scalar leaves whose values differ render in red (before column) / green
// (after column). Non-object payloads fall back to plain pretty-print.
//
// Deliberately simple: no LCS / line-level diff. Audit before/after snapshots
// are shallow-ish objects (10-30 fields); key-level granularity is plenty.

const props = defineProps<{
  before: string | null
  after: string | null
}>()

type JsonValue = string | number | boolean | null | { [key: string]: JsonValue } | JsonValue[]

function safeParse(raw: string | null): JsonValue | undefined {
  if (!raw) return undefined
  try {
    return JSON.parse(raw) as JsonValue
  } catch {
    return undefined
  }
}

interface DiffEntry {
  key: string
  beforeValue: JsonValue | undefined
  afterValue: JsonValue | undefined
  changed: boolean
  beforeOnly: boolean
  afterOnly: boolean
}

function isObject(value: unknown): value is Record<string, JsonValue> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

function diffObjects(
  before: Record<string, JsonValue>,
  after: Record<string, JsonValue>
): DiffEntry[] {
  const keys = new Set([...Object.keys(before), ...Object.keys(after)])
  return [...keys].sort().map((key) => {
    const beforeValue = before[key]
    const afterValue = after[key]
    const beforeOnly = key in before && !(key in after)
    const afterOnly = !(key in before) && key in after
    const changed = !beforeOnly && !afterOnly
      && JSON.stringify(beforeValue) !== JSON.stringify(afterValue)
    return { key, beforeValue, afterValue, changed, beforeOnly, afterOnly }
  })
}

function format(value: JsonValue | undefined): string {
  if (value === undefined) return ''
  return JSON.stringify(value, null, 2)
}

const beforeObj = computed(() => safeParse(props.before))
const afterObj = computed(() => safeParse(props.after))

const diff = computed<DiffEntry[] | null>(() => {
  const b = beforeObj.value
  const a = afterObj.value
  if (isObject(b) && isObject(a)) return diffObjects(b, a)
  if (isObject(b) && a === undefined) {
    return Object.keys(b).sort().map(key => ({
      key,
      beforeValue: b[key],
      afterValue: undefined,
      changed: false,
      beforeOnly: true,
      afterOnly: false
    }))
  }
  if (isObject(a) && b === undefined) {
    return Object.keys(a).sort().map(key => ({
      key,
      beforeValue: undefined,
      afterValue: a[key],
      changed: false,
      beforeOnly: false,
      afterOnly: true
    }))
  }
  return null
})
</script>

<template>
  <div v-if="diff" class="grid grid-cols-2 gap-3">
    <div class="space-y-1">
      <div class="text-xs uppercase text-muted">
        Before
      </div>
      <div class="bg-elevated/40 rounded-md p-3 text-xs font-mono">
        <div v-if="diff.length === 0" class="text-muted italic">
          —
        </div>
        <div
          v-for="entry in diff"
          :key="`b-${entry.key}`"
          :class="{
            'text-default': !entry.beforeOnly && !entry.changed,
            'text-error bg-error/5 -mx-1 px-1 rounded': entry.changed || entry.beforeOnly,
            'opacity-30': entry.afterOnly
          }"
        >
          <span class="text-muted">{{ entry.key }}</span>: <span class="whitespace-pre-wrap break-all">{{ format(entry.beforeValue) || '—' }}</span>
        </div>
      </div>
    </div>
    <div class="space-y-1">
      <div class="text-xs uppercase text-muted">
        After
      </div>
      <div class="bg-elevated/40 rounded-md p-3 text-xs font-mono">
        <div v-if="diff.length === 0" class="text-muted italic">
          —
        </div>
        <div
          v-for="entry in diff"
          :key="`a-${entry.key}`"
          :class="{
            'text-default': !entry.afterOnly && !entry.changed,
            'text-success bg-success/5 -mx-1 px-1 rounded': entry.changed || entry.afterOnly,
            'opacity-30': entry.beforeOnly
          }"
        >
          <span class="text-muted">{{ entry.key }}</span>: <span class="whitespace-pre-wrap break-all">{{ format(entry.afterValue) || '—' }}</span>
        </div>
      </div>
    </div>
  </div>

  <!-- Fallback for non-object payloads (or unparseable JSON) -->
  <div v-else class="grid grid-cols-2 gap-3">
    <div>
      <div class="text-xs uppercase text-muted mb-1">
        Before
      </div>
      <pre class="text-xs bg-elevated/40 p-3 rounded-md overflow-x-auto whitespace-pre-wrap break-all">{{ before ?? '—' }}</pre>
    </div>
    <div>
      <div class="text-xs uppercase text-muted mb-1">
        After
      </div>
      <pre class="text-xs bg-elevated/40 p-3 rounded-md overflow-x-auto whitespace-pre-wrap break-all">{{ after ?? '—' }}</pre>
    </div>
  </div>
</template>
