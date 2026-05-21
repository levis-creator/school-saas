import { describe, expect, it, vi } from 'vitest'
import type { StudentsGateway } from '../ports'
import { createListClassesUseCase } from '../listClassesUseCase'
import type { ClassListItem } from '~/features/students/domain/types'

function klass(overrides: Partial<ClassListItem> = {}): ClassListItem {
  return { id: 'c', name: 'A', level: 'Grade 4', academicYear: '2026', ...overrides }
}

function gateway(listClasses: StudentsGateway['listClasses']): StudentsGateway {
  return {
    listStudents: vi.fn(),
    getStudent: vi.fn(),
    listClasses,
    createStudent: vi.fn(),
    updateStudent: vi.fn(),
    transferStudent: vi.fn(),
    uploadPhoto: vi.fn(),
    removePhoto: vi.fn()
  }
}

describe('listClassesUseCase', () => {
  it('sorts by level then name', async () => {
    const listClasses = vi.fn().mockResolvedValue([
      klass({ id: '1', level: 'Grade 5', name: 'B' }),
      klass({ id: '2', level: 'Grade 4', name: 'B' }),
      klass({ id: '3', level: 'Grade 4', name: 'A' })
    ])
    const useCase = createListClassesUseCase(gateway(listClasses))

    const result = await useCase()
    expect(result.map(c => c.id)).toEqual(['3', '2', '1'])
  })

  it('does not mutate the gateway result', async () => {
    const original = [klass({ id: '1', level: 'B' }), klass({ id: '2', level: 'A' })]
    const listClasses = vi.fn().mockResolvedValue(original)
    const useCase = createListClassesUseCase(gateway(listClasses))

    await useCase()
    expect(original.map(c => c.id)).toEqual(['1', '2'])
  })

  it('propagates gateway errors', async () => {
    const listClasses = vi.fn().mockRejectedValue(new Error('boom'))
    const useCase = createListClassesUseCase(gateway(listClasses))
    await expect(useCase()).rejects.toThrow('boom')
  })
})
