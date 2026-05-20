import type { H3Event } from 'h3'

// Build an upstream URL to the Soma backend that preserves the school
// subdomain from the incoming request.
//
// Why we need this: the backend resolves the active school via the Host
// header (TenantResolutionMiddleware extracts the subdomain). If we forward
// to a flat host like http://localhost:5000, the backend can't tell which
// tenant the call belongs to and any [SubdomainMatch]-protected endpoint
// 403s. The fix is to pass the subdomain through to the backend.
//
// Config: `apiBaseTemplate` carries a literal `{subdomain}` placeholder that
// gets replaced with the subdomain extracted from the incoming Host header.
// Example dev value: http://{subdomain}.lvh.me:5000 → http://acme.lvh.me:5000.
// If the request arrived without a subdomain (e.g. server-side rendering
// against the apex), we fall back to `apiBase` so non-tenant-scoped paths
// like /public/* still work.
export function buildUpstreamUrl(event: H3Event, path: string): string {
  const { apiBaseTemplate, apiBase } = useRuntimeConfig(event)
  const subdomain = extractSubdomain(event)

  const base = subdomain && apiBaseTemplate
    ? apiBaseTemplate.replace('{subdomain}', subdomain)
    : apiBase
  if (!base) {
    throw createError({ statusCode: 500, statusMessage: 'apiBase not configured' })
  }

  const normalizedPath = path.startsWith('/') ? path : `/${path}`
  return `${base.replace(/\/$/, '')}${normalizedPath}`
}

// Pulls the subdomain out of the request's Host header using the configured
// tenancy base domain (e.g. "lvh.me" in dev, "soma.co.ke" in prod). Returns
// null when the host equals the base domain itself, when it doesn't fall
// under that domain at all, or when the base domain isn't configured.
export function extractSubdomain(event: H3Event): string | null {
  const { tenancyBaseDomain } = useRuntimeConfig(event)
  if (!tenancyBaseDomain) return null

  const host = getRequestHost(event, { xForwardedHost: true })
  if (!host) return null

  const hostNoPort = host.split(':')[0]!.toLowerCase()
  const base = tenancyBaseDomain.toLowerCase()

  if (hostNoPort === base) return null
  const suffix = `.${base}`
  if (!hostNoPort.endsWith(suffix)) return null

  const sub = hostNoPort.slice(0, -suffix.length)
  return sub.length === 0 ? null : sub
}
