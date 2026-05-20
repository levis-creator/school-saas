// Mirrors the server-side FluentValidation rules in
// UpsertSchoolFeatureOverrideDtoValidator so the UI can surface field-level
// errors before round-tripping to the API.
export class MissingMaintenanceMessageError extends Error {
  constructor() {
    super('A maintenance message is required when force-disabling a feature for a school.')
    this.name = 'MissingMaintenanceMessageError'
  }
}

export class StaleMaintenanceMessageError extends Error {
  constructor() {
    super('Maintenance message must be empty unless force-disabling the feature.')
    this.name = 'StaleMaintenanceMessageError'
  }
}
