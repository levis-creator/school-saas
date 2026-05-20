// Thrown client-side when a caller forgets to pass a tier slug. The backend
// rejects the same with a 400; failing fast in the use case keeps the change-
// tier dialog responsive and avoids a doomed POST.
export class MissingTargetTierError extends Error {
  constructor() {
    super('Pick a tier before confirming.')
    this.name = 'MissingTargetTierError'
  }
}

// Thrown by changeTier when the requested tier is the one the school is
// already on. Strictly client-side guard — the backend treats it as a no-op.
export class SameTierSelectedError extends Error {
  constructor(public readonly slug: string) {
    super(`The school is already on the "${slug}" tier.`)
    this.name = 'SameTierSelectedError'
  }
}
