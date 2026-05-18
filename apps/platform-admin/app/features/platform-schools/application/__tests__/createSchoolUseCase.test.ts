import { describe, expect, it, vi } from 'vitest'
import type { SchoolsGateway } from '../ports'
import { createCreateSchoolUseCase } from '../createSchoolUseCase'
import { CreateSchoolValidationError } from '~/features/platform-schools/domain/errors'
import type { CreateSchoolInput, CreateSchoolResponse } from '~/features/platform-schools/domain/types'

function gateway(create: SchoolsGateway['create']): SchoolsGateway {
  return {
    list: vi.fn(),
    get: vi.fn(),
    create,
    checkSubdomain: vi.fn(),
    resendInvite: vi.fn(),
    suspend: vi.fn(),
    reactivate: vi.fn()
  }
}

const baseInput: CreateSchoolInput = {
  subdomain: 'acme-academy',
  schoolName: 'Acme Academy',
  tierSlug: 'starter',
  ownerEmail: 'ada@example.com',
  ownerFirstName: 'Ada',
  ownerLastName: 'Lovelace'
}

const sampleResponse: CreateSchoolResponse = {
  schoolId: 'sch_1',
  subdomain: 'acme-academy',
  ownerEmail: 'ada@example.com',
  dashboardUrl: 'https://acme-academy.soma.co.ke',
  inviteUrl: 'https://acme-academy.soma.co.ke/verify?token=abc'
}

describe('createSchoolUseCase', () => {
  it('normalizes input and forwards to the gateway', async () => {
    const create = vi.fn().mockResolvedValue(sampleResponse)
    const useCase = createCreateSchoolUseCase(gateway(create))

    const result = await useCase({
      ...baseInput,
      subdomain: '  ACME-Academy  ',
      ownerEmail: '  Ada@Example.com '
    })

    expect(result).toEqual(sampleResponse)
    expect(create).toHaveBeenCalledWith(expect.objectContaining({
      subdomain: 'acme-academy',
      ownerEmail: 'ada@example.com'
    }))
  })

  it('rejects invalid subdomain format without hitting the gateway', async () => {
    const create = vi.fn()
    const useCase = createCreateSchoolUseCase(gateway(create))

    await expect(useCase({ ...baseInput, subdomain: 'Bad Subdomain!' }))
      .rejects.toBeInstanceOf(CreateSchoolValidationError)
    expect(create).not.toHaveBeenCalled()
  })

  it('rejects invalid email without hitting the gateway', async () => {
    const create = vi.fn()
    const useCase = createCreateSchoolUseCase(gateway(create))

    await expect(useCase({ ...baseInput, ownerEmail: 'not-an-email' }))
      .rejects.toBeInstanceOf(CreateSchoolValidationError)
    expect(create).not.toHaveBeenCalled()
  })

  it('rejects malformed brand color', async () => {
    const create = vi.fn()
    const useCase = createCreateSchoolUseCase(gateway(create))

    await expect(useCase({ ...baseInput, brandPrimaryColor: 'notahex' }))
      .rejects.toBeInstanceOf(CreateSchoolValidationError)
  })

  it('rejects oversize notes', async () => {
    const create = vi.fn()
    const useCase = createCreateSchoolUseCase(gateway(create))

    await expect(useCase({ ...baseInput, notes: 'x'.repeat(2049) }))
      .rejects.toBeInstanceOf(CreateSchoolValidationError)
  })

  it('strips empty optional fields to null', async () => {
    const create = vi.fn().mockResolvedValue(sampleResponse)
    const useCase = createCreateSchoolUseCase(gateway(create))

    await useCase({ ...baseInput, brandPrimaryColor: '   ', notes: '' })

    expect(create).toHaveBeenCalledWith(expect.objectContaining({
      brandPrimaryColor: null,
      notes: null
    }))
  })
})
