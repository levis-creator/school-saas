import { describe, expect, it, vi } from 'vitest'
import type { StudentsGateway } from '../ports'
import { createTransferStudentUseCase } from '../transferStudentUseCase'
import { Gender, StudentStatus, type Student } from '~/features/students/domain/types'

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
    currentClassId: 'c1',
    photoUrl: null,
    userId: null,
    xmin: 3
  }
}

function gateway(transferStudent: StudentsGateway['transferStudent']): StudentsGateway {
  return {
    listStudents: vi.fn(),
    getStudent: vi.fn(),
    listClasses: vi.fn(),
    createStudent: vi.fn(),
    updateStudent: vi.fn(),
    transferStudent,
    uploadPhoto: vi.fn(),
    removePhoto: vi.fn()
  }
}

describe('transferStudentUseCase', () => {
  it('trims the target class id and forwards the xmin', async () => {
    const transferStudent = vi.fn().mockResolvedValue(student())
    const useCase = createTransferStudentUseCase(gateway(transferStudent))

    await useCase('s1', { targetClassId: '  c2  ', xmin: 3 })
    expect(transferStudent).toHaveBeenCalledWith('s1', { targetClassId: 'c2', xmin: 3 })
  })

  it('throws when the target class id is blank', async () => {
    const transferStudent = vi.fn()
    const useCase = createTransferStudentUseCase(gateway(transferStudent))

    await expect(useCase('s1', { targetClassId: '   ', xmin: 3 })).rejects.toThrow(/select a class/i)
    expect(transferStudent).not.toHaveBeenCalled()
  })

  it('propagates gateway errors', async () => {
    const transferStudent = vi.fn().mockRejectedValue(new Error('boom'))
    const useCase = createTransferStudentUseCase(gateway(transferStudent))
    await expect(useCase('s1', { targetClassId: 'c2', xmin: 3 })).rejects.toThrow('boom')
  })
})
