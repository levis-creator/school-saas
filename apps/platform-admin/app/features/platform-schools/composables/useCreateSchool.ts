import { ref } from 'vue'
import { createHttpSchoolsGateway } from '~/features/platform-schools/infrastructure/httpSchoolsGateway'
import { createCreateSchoolUseCase } from '~/features/platform-schools/application/createSchoolUseCase'
import { createCheckSubdomainUseCase } from '~/features/platform-schools/application/checkSubdomainUseCase'
import { createResendInviteUseCase } from '~/features/platform-schools/application/resendInviteUseCase'
import type { CreateSchoolInput, SubdomainAvailability } from '~/features/platform-schools/domain/types'

// Composition root for the create-school wizard. Exposes the imperative create
// action plus debounced subdomain checking for the live availability badge.
//
// `availability` stays null until the first check completes, so the badge can
// render "checking…" only when `checking.value && availability.value === null`
// and a stable result otherwise.
export function useCreateSchool() {
  const api = useApi()
  const gateway = createHttpSchoolsGateway(api)
  const create = createCreateSchoolUseCase(gateway)
  const check = createCheckSubdomainUseCase(gateway)
  const resend = createResendInviteUseCase(gateway)

  const checking = ref(false)
  const availability = ref<SubdomainAvailability | null>(null)
  const submitting = ref(false)

  // 350 ms matches the spec — long enough to skip every keystroke, short
  // enough that the badge feels responsive after the user pauses typing.
  const checkSubdomain = useDebounceFn(async (subdomain: string) => {
    const normalized = subdomain.trim().toLowerCase()
    if (!normalized) {
      availability.value = null
      checking.value = false
      return
    }
    checking.value = true
    try {
      availability.value = await check(normalized)
    } catch (err) {
      // Surface as "unknown" rather than crashing the wizard — the create POST
      // will still reject with a friendly server error if the subdomain is bad.
      availability.value = null
      throw err
    } finally {
      checking.value = false
    }
  }, 350)

  async function createSchool(input: CreateSchoolInput) {
    submitting.value = true
    try {
      return await create(input)
    } finally {
      submitting.value = false
    }
  }

  async function resendInvite(id: string) {
    return await resend(id)
  }

  return {
    availability,
    checking,
    submitting,
    checkSubdomain,
    createSchool,
    resendInvite
  }
}
