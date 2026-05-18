import { createHttpPlatformRolesGateway } from '~/features/platform-roles/infrastructure/httpPlatformRolesGateway'
import { createListRolesUseCase } from '~/features/platform-roles/application/listRolesUseCase'
import { createUpdateRolePermissionsUseCase } from '~/features/platform-roles/application/updateRolePermissionsUseCase'
import {
  createCreateRoleUseCase,
  createDeleteRoleUseCase,
  createUpdateRoleUseCase
} from '~/features/platform-roles/application/roleCrudUseCases'
import type {
  CreatePlatformRoleInput,
  UpdatePlatformRoleInput
} from '~/features/platform-roles/domain/types'

// Composition root for the roles management view: reactive `useAsyncData`
// list plus imperative create/update/delete + permissions-update actions
// that refresh the list on success.
export function usePlatformRoles() {
  const api = useApi()
  const gateway = createHttpPlatformRolesGateway(api)
  const list = createListRolesUseCase(gateway)
  const create = createCreateRoleUseCase(gateway)
  const updateMeta = createUpdateRoleUseCase(gateway)
  const remove = createDeleteRoleUseCase(gateway)
  const updatePerms = createUpdateRolePermissionsUseCase(gateway)

  const query = useAsyncData('platform-roles', () => list(), { server: false })

  async function createRole(input: CreatePlatformRoleInput) {
    const result = await create(input)
    await query.refresh()
    return result
  }

  async function updateRole(roleId: string, input: UpdatePlatformRoleInput) {
    const result = await updateMeta(roleId, input)
    await query.refresh()
    return result
  }

  async function deleteRole(roleId: string) {
    await remove(roleId)
    await query.refresh()
  }

  async function updateRolePermissions(roleId: string, permissions: string[]) {
    const result = await updatePerms(roleId, permissions)
    await query.refresh()
    return result
  }

  return {
    ...query,
    createRole,
    updateRole,
    deleteRole,
    updateRolePermissions
  }
}
