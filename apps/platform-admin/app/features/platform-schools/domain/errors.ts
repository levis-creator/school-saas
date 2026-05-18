// Thrown when a caller tries to suspend a school without supplying a reason.
// The backend treats reason as mandatory (DomainException "missing_reason");
// catching it client-side keeps the dialog responsive without a round trip.
export class MissingSuspendReasonError extends Error {
  constructor() {
    super('A reason is required to suspend a school.')
    this.name = 'MissingSuspendReasonError'
  }
}

// Client-side guard mirroring backend FluentValidation rules so the wizard
// can short-circuit a doomed POST. Each error carries the field name so the
// wizard step can highlight it.
export class CreateSchoolValidationError extends Error {
  constructor(public readonly field: string, message: string) {
    super(message)
    this.name = 'CreateSchoolValidationError'
  }
}

// Thrown by the gateway when the backend rejects a duplicate subdomain or
// owner email with 409. Wrapping it lets the wizard render a friendly hint
// pointing at the offending step.
export class CreateSchoolConflictError extends Error {
  constructor(public readonly field: 'subdomain' | 'ownerEmail', message: string) {
    super(message)
    this.name = 'CreateSchoolConflictError'
  }
}
