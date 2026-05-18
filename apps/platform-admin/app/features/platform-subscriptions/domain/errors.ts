// Domain-level guards so the dialogs can short-circuit obvious bad input
// without making a doomed POST. Each maps onto a backend DomainException
// that would otherwise come back as a 400.

export class SubscriptionRequiresSchoolError extends Error {
  constructor() {
    super('Select a school before creating a subscription.')
    this.name = 'SubscriptionRequiresSchoolError'
  }
}

export class SubscriptionRequiresTierError extends Error {
  constructor() {
    super('Pick a subscription tier.')
    this.name = 'SubscriptionRequiresTierError'
  }
}

export class MissingSuspendReasonError extends Error {
  constructor() {
    super('A reason is required to suspend a subscription.')
    this.name = 'MissingSuspendReasonError'
  }
}

export class MissingCancelReasonError extends Error {
  constructor() {
    super('A reason is required to cancel a subscription.')
    this.name = 'MissingCancelReasonError'
  }
}
