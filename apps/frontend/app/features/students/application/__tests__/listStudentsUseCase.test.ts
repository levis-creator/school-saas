import { describe, expect, it, vi } from 'vitest'
import type { StudentsGateway } from '../ports'
import { createListStudentsUseCase } from '../listStudentsUseCase'
import type { Paginated, StudentListItem } from '~/features/students/domain/types'

function emptyPage(): Paginated<StudentListItem> {
  return { items: [], page: 1, pageSize: 25, totalItems: 0, totalPages: 0 }
}

function gateway(listStudents: StudentsGateway['listStudents']): StudentsGateway {
  return {
    listStudents,
    getStudent: vi.fn(),
    listClasses: vi.fn(),
    createStudent: vi.fn(),
    updateStudent: vi.fn(),
    transferStudent: vi.fn(),
    uploadPhoto: vi.fn(),
    removePhoto: vi.fn()
  }
}

describe('listStudentsUseCase', () => {
  it('trims search and drops it when blank', async () => {
    const listStudents = vi.fn().mockResolvedValue(emptyPage())
    const useCase = createListStudentsUseCase(gateway(listStudents))

    await useCase({ page: 1, pageSize: 25, search: '  Asha  ' })
    expect(listStudents).toHaveBeenCalledWith(expect.objectContaining({ search: 'Asha' }))

    await useCase({ page: 1, pageSize: 25, search: '   ' })
    expect(listStudents).toHaveBeenLastCalledWith(expect.objectContaining({ search: undefined }))
  })

  it('drops an empty classId filter', async () => {
    const listStudents = vi.fn().mockResolvedValue(emptyPage())
    const useCase = createListStudentsUseCase(gateway(listStudents))

    await useCase({ page: 1, pageSize: 25, classId: null })
    expect(listStudents).toHaveBeenCalledWith(expect.objectContaining({ classId: undefined }))

    await useCase({ page: 1, pageSize: 25, classId: 'c_1' })
    expect(listStudents).toHaveBeenLastCalledWith(expect.objectContaining({ classId: 'c_1' }))
  })

  it('floors page to 1 and clamps pageSize to [1, 200]', async () => {
    const listStudents = vi.fn().mockResolvedValue(emptyPage())
    const useCase = createListStudentsUseCase(gateway(listStudents))

    await useCase({ page: 0, pageSize: 9999 })
    expect(listStudents).toHaveBeenCalledWith(expect.objectContaining({ page: 1, pageSize: 200 }))

    await useCase({ page: -3, pageSize: 0 })
    expect(listStudents).toHaveBeenLastCalledWith(expect.objectContaining({ page: 1, pageSize: 1 }))
  })

  it('propagates gateway errors', async () => {
    const listStudents = vi.fn().mockRejectedValue(new Error('boom'))
    const useCase = createListStudentsUseCase(gateway(listStudents))
    await expect(useCase({ page: 1, pageSize: 25 })).rejects.toThrow('boom')
  })
})
