// Mirrors backend DomainException("missing_message", ...). Caught client-side
// so the form can short-circuit before a doomed POST.
export class MissingAnnouncementMessageError extends Error {
  constructor() {
    super('Announcement message cannot be empty.')
    this.name = 'MissingAnnouncementMessageError'
  }
}

// Mirrors backend DomainException("invalid_schedule", ...).
export class InvalidScheduleError extends Error {
  constructor() {
    super('Announcement end time must be after its start time.')
    this.name = 'InvalidScheduleError'
  }
}
