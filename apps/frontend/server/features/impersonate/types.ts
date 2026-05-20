// Server-side mirror of the admin redeem response. Kept local to the school
// frontend so the cross-app boundary stays explicit — the school server never
// imports from the admin app's source.
export interface RedeemedImpersonationToken {
  accessToken: string
  expiresAt: string
  schoolId: string
  userId: string
  platformUserId: string
}
