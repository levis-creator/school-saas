import { describe, expect, it, vi } from 'vitest'
import type { GuardiansGateway } from '../guardianPorts'
import { createCreateGuardianUseCase } from '../createGuardianUseCase'
import { createUpdateGuardianUseCase } from '../updateGuardianUseCase'
import type { CreateGuardianInput } from '~/features/students/domain/guardian'

function gateway(overrides: Partial<GuardiansGateway> = {}): GuardiansGateway {
  return {
    listForStudent: vi.fn(),
    create: vi.fn(),
    update: vi.fn(),
    linkExisting: vi.fn(),
    unlink: vi.fn(),
    search: vi.fn(),
    ...overrides
  }
}

function input(overrides: Partial<CreateGuardianInput> = {}): CreateGuardianInput {
  return {
    firstName: 'Jane',
    lastName: 'Doe',
    phone: '+254700000001',
    email: null,
    relationship: null,
    isPrimaryContact: false,
    ...overrides
  }
}

describe('createGuardianUseCase', () => {
  it('trims fields and collapses blank email/relationship to null', async () => {
    const create = vi.fn().mockResolvedValue({ id: 'g1' })
    const useCase = createCreateGuardianUseCase(gateway({ create }))

    await useCase('s1', input({ firstName: '  Jane ', phone: ' +254 700 000 001 ', email: '   ', relationship: '  ' }))
    expect(create).toHaveBeenCalledWith('s1', expect.objectContaining({
      firstName: 'Jane',
      phone: '+254 700 000 001',
      email: null,
      relationship: null
    }))
  })

  it('keeps non-empty email/relationship', async () => {
    const create = vi.fn().mockResolvedValue({ id: 'g1' })
    const useCase = createCreateGuardianUseCase(gateway({ create }))

    await useCase('s1', input({ email: ' jane@example.com ', relationship: ' Mother ' }))
    expect(create).toHaveBeenCalledWith('s1', expect.objectContaining({
      email: 'jane@example.com',
      relationship: 'Mother'
    }))
  })

  it('propagates gateway errors', async () => {
    const create = vi.fn().mockRejectedValue(new Error('boom'))
    const useCase = createCreateGuardianUseCase(gateway({ create }))
    await expect(useCase('s1', input())).rejects.toThrow('boom')
  })
})

describe('updateGuardianUseCase', () => {
  it('normalises fields and carries the xmin through', async () => {
    const update = vi.fn().mockResolvedValue({ id: 'g1' })
    const useCase = createUpdateGuardianUseCase(gateway({ update }))

    await useCase('s1', 'g1', { ...input({ firstName: ' Jane ' }), xmin: 7 })
    expect(update).toHaveBeenCalledWith('s1', 'g1', expect.objectContaining({
      firstName: 'Jane',
      xmin: 7
    }))
  })
})
