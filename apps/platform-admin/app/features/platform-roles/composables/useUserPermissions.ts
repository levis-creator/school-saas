import { createHttpPlatformRolesGateway } from '~/features/platform-roles/infrastructure/httpPlatformRolesGateway'
import {
  createGetUserPermissionsUseCase,
  createUpdateUserOverridesUseCase
} from '~/features/platform-roles/application/userPermissionsUseCases'

// Imperative pair used by the operator permissions dialog. Returns both the
// "load now" and "save" callbacks; the dialog owns local state for unsaved
// edits so callers can cancel without writing to the server.
export function useUserPermissions() {
  const api = useApi()
  const gateway = createHttpPlatformRolesGateway(api)
  return {
    load: createGetUserPermissionsUseCase(gateway),
    save: createUpdateUserOverridesUseCase(gateway)
  }
}
