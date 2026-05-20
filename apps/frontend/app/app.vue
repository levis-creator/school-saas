<script setup lang="ts">
const colorMode = useColorMode()

const color = computed(() => colorMode.value === 'dark' ? '#1b1718' : 'white')

useHead({
  meta: [
    { charset: 'utf-8' },
    { name: 'viewport', content: 'width=device-width, initial-scale=1' },
    { key: 'theme-color', name: 'theme-color', content: color }
  ],
  link: [
    { rel: 'icon', href: '/favicon.ico' }
  ],
  htmlAttrs: {
    lang: 'en'
  }
})

const title = 'Soma — School dashboard'
const description = 'Run your school on Soma: students, attendance, fees, timetables, and parent comms in one place.'

useSeoMeta({
  title,
  description,
  ogTitle: title,
  ogDescription: description,
  twitterCard: 'summary_large_image'
})
</script>

<template>
  <UApp>
    <NuxtLoadingIndicator />

    <NuxtLayout>
      <NuxtPage />
    </NuxtLayout>

    <!-- Globally-mounted: the 402 interceptor in useApi() opens this so any
         gated API call surfaces an upgrade prompt without each page wiring it. -->
    <UpgradeRequiredModal />

    <!-- Globally-mounted: the 503 interceptor in useApi() opens this when an
         operator has killed a feature, surfacing the maintenance message. -->
    <FeatureUnavailableBanner />
  </UApp>
</template>
