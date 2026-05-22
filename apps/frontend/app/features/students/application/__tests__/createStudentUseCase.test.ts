import { describe, expect, it, vi } from 'vitest'
import type { StudentsGateway } from '../ports'
import { createCreateStudentUseCase } from '../createStudentUseCase'
import { Gender, type CreateStudentInput, type Student } from '~/features/students/domain/types'

function student(): Student {
  return {
    id: 's1',
    admissionNumber: 'ADM-001',
    firstName: 'Asha',
    lastName: 'Mwangi',
    middleName: null,
    dateOfBirth: '2015-01-01',
    gender: Gender.Female,
    status: 0,
    currentClassId: null,
    photoUrl: null,
    userId: null,
    xmin: 1
  }
}

function gateway(createStudent: StudentsGateway['createStudent']): StudentsGateway {
  return {
    listStudents: vi.fn(),
    getStudent: vi.fn(),
    listClasses: vi.fn(),
    createStudent,
    updateStudent: vi.fn(),
    transferStudent: vi.fn(),
    uploadPhoto: vi.fn(),
    removePhoto: vi.fn()
  }
}

function input(overrides: Partial<CreateStudentInput> = {}): CreateStudentInput {
  return {
    admissionNumber: 'adm-001',
    firstName: 'Asha',
    lastName: 'Mwangi',
    middleName: null,
    dateOfBirth: '2015-01-01',
    gender: Gender.Female,
    currentClassId: null,
    ...overrides
  }
}

describe('createStudentUseCase', () => {
  it('upper-cases and trims the admission number', async () => {
    const createStudent = vi.fn().mockResolvedValue(student())
    const useCase = createCreateStudentUseCase(gateway(createStudent))

    await useCase(input({ admissionNumber: '  adm-001  ' }))
    expect(createStudent).toHaveBeenCalledWith(expect.objectContaining({ admissionNumber: 'ADM-001' }))
  })

  it('trims names and collapses a blank middle name to null', async () => {
    const createStudent = vi.fn().mockResolvedValue(student())
    const useCase = createCreateStudentUseCase(gateway(createStudent))

    await useCase(input({ firstName: '  Asha ', lastName: ' Mwangi ', middleName: '   ' }))
    expect(createStudent).toHaveBeenCalledWith(expect.objectContaining({
      firstName: 'Asha',
      lastName: 'Mwangi',
      middleName: null
    }))
  })

  it('collapses an empty class id to null', async () => {
    const createStudent = vi.fn().mockResolvedValue(student())
    const useCase = createCreateStudentUseCase(gateway(createStudent))

    await useCase(input({ currentClassId: '' }))
    expect(createStudent).toHaveBeenCalledWith(expect.objectContaining({ currentClassId: null }))
  })

  it('propagates gateway errors', async () => {
    const createStudent = vi.fn().mockRejectedValue(new Error('boom'))
    const useCase = createCreateStudentUseCase(gateway(createStudent))
    await expect(useCase(input())).rejects.toThrow('boom')
  })
})
