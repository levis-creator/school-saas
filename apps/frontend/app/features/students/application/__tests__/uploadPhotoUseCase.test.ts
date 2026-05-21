import { describe, expect, it, vi } from 'vitest'
import type { StudentsGateway } from '../ports'
import { createUploadPhotoUseCase } from '../uploadPhotoUseCase'
import { MAX_PHOTO_BYTES } from '~/features/students/domain/types'

function gateway(uploadPhoto: StudentsGateway['uploadPhoto']): StudentsGateway {
  return {
    listStudents: vi.fn(),
    getStudent: vi.fn(),
    listClasses: vi.fn(),
    createStudent: vi.fn(),
    updateStudent: vi.fn(),
    transferStudent: vi.fn(),
    uploadPhoto,
    removePhoto: vi.fn()
  }
}

function file(type: string, size: number): File {
  return { type, size } as unknown as File
}

describe('uploadPhotoUseCase', () => {
  it('uploads a valid image', async () => {
    const uploadPhoto = vi.fn().mockResolvedValue({ id: 's1' })
    const useCase = createUploadPhotoUseCase(gateway(uploadPhoto))

    const f = file('image/png', 1024)
    await useCase('s1', f)
    expect(uploadPhoto).toHaveBeenCalledWith('s1', f)
  })

  it('rejects an unsupported type before uploading', async () => {
    const uploadPhoto = vi.fn()
    const useCase = createUploadPhotoUseCase(gateway(uploadPhoto))

    await expect(useCase('s1', file('application/pdf', 1024))).rejects.toThrow(/JPEG, PNG, or WebP/)
    expect(uploadPhoto).not.toHaveBeenCalled()
  })

  it('rejects a file over the size limit', async () => {
    const uploadPhoto = vi.fn()
    const useCase = createUploadPhotoUseCase(gateway(uploadPhoto))

    await expect(useCase('s1', file('image/jpeg', MAX_PHOTO_BYTES + 1))).rejects.toThrow(/5 MB/)
    expect(uploadPhoto).not.toHaveBeenCalled()
  })

  it('propagates gateway errors', async () => {
    const uploadPhoto = vi.fn().mockRejectedValue(new Error('boom'))
    const useCase = createUploadPhotoUseCase(gateway(uploadPhoto))
    await expect(useCase('s1', file('image/png', 1024))).rejects.toThrow('boom')
  })
})
