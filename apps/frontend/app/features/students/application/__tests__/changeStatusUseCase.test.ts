import { describe, expect, it, vi } from 'vitest'
import type { StudentsGateway } from '../ports'
import { createChangeStatusUseCase } from '../changeStatusUseCase'
import { Gender, StudentStatus, type Student } from '~/features/students/domain/types'

function student(overrides: Partial<Student> = {}): Student {
  return {
    id: 's1',
    admissionNumber: 'ADM-001',
    firstName: 'Asha',
    lastName: 'Mwangi',
    middleName: 'N',
    dateOfBirth: '2015-01-01',
    gender: Gender.Female,
    status: StudentStatus.Active,
    currentClassId: 'c1',
    photoUrl: null,
    userId: null,
    xmin: 9,
    ...overrides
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

describe('changeStatusUseCase', () => {
  it('resends current fields with the new status and xmin', async () => {
    const updateStudent = vi.fn().mockResolvedValue(student({ status: StudentStatus.Graduated }))
    const useCase = createChangeStatusUseCase(gateway(updateStudent))

    await useCase(student(), StudentStatus.Graduated)
    expect(updateStudent).toHaveBeenCalledWith('s1', {
      firstName: 'Asha',
      lastName: 'Mwangi',
      middleName: 'N',
      dateOfBirth: '2015-01-01',
      gender: Gender.Female,
      status: StudentStatus.Graduated,
      xmin: 9
    })
  })

  it('rejects a no-op status change', async () => {
    const updateStudent = vi.fn()
    const useCase = createChangeStatusUseCase(gateway(updateStudent))

    await expect(useCase(student({ status: StudentStatus.Active }), StudentStatus.Active))
      .rejects.toThrow(/already has that status/i)
    expect(updateStudent).not.toHaveBeenCalled()
  })

  it('propagates gateway errors', async () => {
    const updateStudent = vi.fn().mockRejectedValue(new Error('boom'))
    const useCase = createChangeStatusUseCase(gateway(updateStudent))
    await expect(useCase(student(), StudentStatus.Suspended)).rejects.toThrow('boom')
  })
})
