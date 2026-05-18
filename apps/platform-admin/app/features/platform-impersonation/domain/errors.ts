// Mirror of the backend DomainException("missing_reason") guard. Catching it
// in the use case avoids a doomed round-trip when the dialog accidentally
// submits an empty reason.
export class MissingImpersonationReasonError extends Error {
  constructor() {
    super('A reason is required to start an impersonation session.')
    this.name = 'MissingImpersonationReasonError'
  }
}
