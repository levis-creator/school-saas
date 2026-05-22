// A user account as shown in the "link account" picker. Mirrors the subset of
// the identity UserListItemDto (GET /users) the picker needs.
export interface UserLookupItem {
  id: string
  firstName: string
  lastName: string
  email: string
  roleSlug: string
}

export function userLookupName(u: { firstName: string, lastName: string }): string {
  return `${u.firstName} ${u.lastName}`.trim()
}
