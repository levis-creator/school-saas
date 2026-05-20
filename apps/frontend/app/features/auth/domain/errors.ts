// Domain errors — thrown by use cases, mapped to UX by the composable/component
// layer. Carrying types not status codes keeps the UI decoupled from HTTP.

export class InvalidCredentialsError extends Error {
  constructor() {
    super('Invalid email or password.')
    this.name = 'InvalidCredentialsError'
  }
}

export class SchoolNotResolvedError extends Error {
  constructor() {
    super('Visit your school subdomain to sign in.')
    this.name = 'SchoolNotResolvedError'
  }
}

export class AuthServiceUnavailableError extends Error {
  constructor() {
    super('Authentication service is unavailable.')
    this.name = 'AuthServiceUnavailableError'
  }
}
