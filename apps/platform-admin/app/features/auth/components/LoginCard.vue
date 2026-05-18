<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import { InvalidCredentialsError } from '~/features/auth/domain/errors'

const route = useRoute()
const { login } = useAuth()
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
    await login(event.data.email, event.data.password)
    toast.add({ title: 'Signed in', color: 'success', icon: 'i-lucide-check-circle' })
    const raw = typeof route.query.redirect === 'string' ? route.query.redirect : '/'
    // Only allow relative same-app redirects — block protocol-relative or external URLs.
    const safe = raw.startsWith('/') && !raw.startsWith('//') ? raw : '/'
    await navigateTo(safe)
  } catch (err: unknown) {
    errorMessage.value = err instanceof InvalidCredentialsError
      ? 'Invalid email or password.'
      : 'Unable to sign in. Please try again.'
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
      <UIcon name="i-lucide-shield-check" class="size-8 text-primary" />
      <div>
        <h1 class="text-lg font-semibold text-highlighted">
          Soma Platform Admin
        </h1>
        <p class="text-sm text-muted">
          Sign in to manage tenants and platform operations.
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
          placeholder="you@soma.co.ke"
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
        Lost access? Contact your platform administrator.
      </p>
    </template>
  </UCard>
</template>
