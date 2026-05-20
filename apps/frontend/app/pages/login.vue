<script setup lang="ts">
definePageMeta({
  layout: 'auth',
  auth: false
})

useSeoMeta({
  title: 'Sign in — Soma'
})

// If a session already exists, skip the form and go where the user came from.
const { data: session } = useSchoolSession()
const route = useRoute()
if (session.value) {
  const raw = typeof route.query.redirect === 'string' ? route.query.redirect : '/'
  const safe = raw.startsWith('/') && !raw.startsWith('//') ? raw : '/'
  await navigateTo(safe, { replace: true })
}
</script>

<template>
  <LoginCard />
</template>
