<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import {
  InvalidCredentialsError,
  SchoolNotResolvedError
} from '~/features/auth/domain/errors'

const route = useRoute()
const { signIn } = useSchoolSession()
const toast = useToast()

const schema = z.object({
  email: z.string().email('Enter a valid email'),
  password: z.string().min(1, 'Password is required')
})

type LoginInput = z.output<typeof schema>

const state = reactive<Partial<LoginInput>>({
  email: '',
  password: ''
})

const submitting = ref(false)
const errorMessage = ref<string | null>(null)

async function onSubmit(event: FormSubmitEvent<LoginInput>) {
  submitting.value = true
  errorMessage.value = null
  try {
    await signIn(event.data.email, event.data.password)
    toast.add({ title: 'Signed in', color: 'success', icon: 'i-lucide-check-circle' })
    const raw = typeof route.query.redirect === 'string' ? route.query.redirect : '/'
    // Only allow relative same-app redirects — block protocol-relative or external URLs.
    const safe = raw.startsWith('/') && !raw.startsWith('//') ? raw : '/'
    await navigateTo(safe)
  } catch (err: unknown) {
    if (err instanceof InvalidCredentialsError) {
      errorMessage.value = 'Invalid email or password.'
    } else if (err instanceof SchoolNotResolvedError) {
      errorMessage.value = 'Visit your school subdomain to sign in (e.g. acme.soma.co.ke).'
    } else {
      errorMessage.value = 'Unable to sign in. Please try again.'
    }
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UCard
    :ui="{
      root: 'shadow-lg ring-default',
      header: 'flex flex-col items-center gap-2 text-center'
    }"
  >
    <template #header>
      <UIcon name="i-lucide-graduation-cap" class="size-8 text-primary" />
      <div>
        <h1 class="text-lg font-semibold text-highlighted">
          Sign in to Soma
        </h1>
        <p class="text-sm text-muted">
          Use the account your school administrator provided.
        </p>
      </div>
    </template>

    <UForm
      :schema="schema"
      :state="state"
      class="flex flex-col gap-4"
      @submit="onSubmit"
    >
      <UFormField label="Email" name="email" required>
        <UInput
          v-model="state.email"
          type="email"
          autocomplete="email"
          placeholder="you@example.com"
          icon="i-lucide-mail"
          class="w-full"
          :disabled="submitting"
        />
      </UFormField>

      <UFormField label="Password" name="password" required>
        <UInput
          v-model="state.password"
          type="password"
          autocomplete="current-password"
          placeholder="Your password"
          icon="i-lucide-lock"
          class="w-full"
          :disabled="submitting"
        />
      </UFormField>

      <UAlert
        v-if="errorMessage"
        color="error"
        variant="soft"
        :title="errorMessage"
        icon="i-lucide-circle-alert"
      />

      <UButton
        type="submit"
        block
        :loading="submitting"
        label="Sign in"
      />
    </UForm>

    <template #footer>
      <p class="text-xs text-muted text-center">
        Forgot your password? Ask your school administrator to reset it.
      </p>
    </template>
  </UCard>
</template>
