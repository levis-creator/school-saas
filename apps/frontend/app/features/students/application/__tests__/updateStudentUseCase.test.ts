import { describe, expect, it, vi } from 'vitest'
import type { StudentsGateway } from '../ports'
import { createUpdateStudentUseCase } from '../updateStudentUseCase'
import { Gender, StudentStatus, type Student, type UpdateStudentInput } from '~/features/students/domain/types'

function student(): Student {
  return {
    id: 's1',
    admissionNumber: 'ADM-001',
    firstName: 'Asha',
    lastName: 'Mwangi',
    middleName: null,
    dateOfBirth: '2015-01-01',
    gender: Gender.Female,
    status: StudentStatus.Active,
    currentClassId: null,
    photoUrl: null,
    userId: null,
    xmin: 7
  }
}

function gateway(updateStudent: StudentsGateway['updateStudent']): StudentsGateway {
  return {
    listStudents: vi.fn(),
    getStudent: vi.fn(),
    listClasses: vi.fn(),
    createStudent: vi.fn(),
    updateStudent,
    transferStudent: vi.fn(),
    uploadPhoto: vi.fn(),
    removePhoto: vi.fn()
  }
}

function input(overrides: Partial<UpdateStudentInput> = {}): UpdateStudentInput {
  return {
    firstName: 'Asha',
    lastName: 'Mwangi',
    middleName: null,
    dateOfBirth: '2015-01-01',
    gender: Gender.Female,
    status: StudentStatus.Active,
    xmin: 7,
    ...overrides
  }
}

describe('updateStudentUseCase', () => {
  it('passes the id through and trims names', async () => {
    const updateStudent = vi.fn().mockResolvedValue(student())
    const useCase = createUpdateStudentUseCase(gateway(updateStudent))

    await useCase('s1', input({ firstName: '  Asha ', lastName: ' Mwangi ' }))
    expect(updateStudent).toHaveBeenCalledWith('s1', expect.objectContaining({
      firstName: 'Asha',
      lastName: 'Mwangi'
    }))
  })

  it('collapses a blank middle name to null', async () => {
    const updateStudent = vi.fn().mockResolvedValue(student())
    const useCase = createUpdateStudentUseCase(gateway(updateStudent))

    await useCase('s1', input({ middleName: '  ' }))
    expect(updateStudent).toHaveBeenCalledWith('s1', expect.objectContaining({ middleName: null }))
  })

  it('carries status and xmin through untouched', async () => {
    const updateStudent = vi.fn().mockResolvedValue(student())
    const useCase = createUpdateStudentUseCase(gateway(updateStudent))

    await useCase('s1', input({ status: StudentStatus.Suspended, xmin: 42 }))
    expect(updateStudent).toHaveBeenCalledWith('s1', expect.objectContaining({
      status: StudentStatus.Suspended,
      xmin: 42
    }))
  })

  it('propagates gateway errors', async () => {
    const updateStudent = vi.fn().mockRejectedValue(new Error('boom'))
    const useCase = createUpdateStudentUseCase(gateway(updateStudent))
    await expect(useCase('s1', input())).rejects.toThrow('boom')
  })
})
