import { z } from 'zod'
import type { BackendLoginResponse, ClientSessionResponse } from '~~/server/features/auth/types'
import { setRefreshCookie } from '~~/server/features/auth/refreshCookie'

const bodySchema = z.object({
  email: z.string().email(),
  password: z.string().min(1)
})

export default defineEventHandler(async (event): Promise<ClientSessionResponse> => {
  const parsed = await readValidatedBody(event, bodySchema.safeParse)
  if (!parsed.success) {
    throw createError({
      statusCode: 400,
      statusMessage: 'Invalid request',
      data: { issues: parsed.error.flatten() }
    })
  }

  const { apiBase } = useRuntimeConfig(event)
  let backend: BackendLoginResponse
  try {
    backend = await $fetch<BackendLoginResponse>(`${apiBase}/platform/auth/login`, {
      method: 'POST',
      body: parsed.data
    })
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, status?: number })?.statusCode
      ?? (err as { status?: number })?.status
      ?? 500
    if (status === 401 || status === 400) {
      throw createError({ statusCode: 401, statusMessage: 'Invalid credentials' })
    }
    throw createError({ statusCode: 502, statusMessage: 'Authentication service unavailable' })
  }

  setRefreshCookie(event, backend.refreshToken)

  const { refreshToken: _stripped, ...clientResult } = backend
  return clientResult
})
