import { readSchoolSessionCookie } from '~~/server/features/auth/sessionCookie'
import { buildUpstreamUrl } from '~~/server/utils/upstreamUrl'

// Same-origin proxy from /api/proxy/* to the Soma backend. The client uses
// this rather than calling the backend directly so:
//   1. No CORS preflight — the Nuxt server, not the browser, is the cross-origin caller.
//   2. The access token stays in an httpOnly cookie — JS can't read it.
//   3. A single chokepoint exists for adding correlation IDs / logging later.
//   4. The school subdomain is carried through so [SubdomainMatch] endpoints
//      (e.g. /me, /students) work — see buildUpstreamUrl.
//
// Missing session => 401, which the client maps to a login redirect.
export default defineEventHandler(async (event) => {
  const session = readSchoolSessionCookie(event)
  if (!session) {
    throw createError({ statusCode: 401, statusMessage: 'No school session' })
  }

  // [...path] captures everything after /api/proxy/ as an array; rejoin with
  // slashes. event.path also carries the original query string, which we
  // preserve verbatim.
  const params = getRouterParams(event)
  const segments = params.path
  const subpath = Array.isArray(segments) ? segments.join('/') : String(segments ?? '')

  const queryIndex = event.path?.indexOf('?') ?? -1
  const query = queryIndex >= 0 ? event.path!.slice(queryIndex) : ''
  const url = buildUpstreamUrl(event, `/${subpath}${query}`)

  const method = event.method as string
  const hasBody = method !== 'GET' && method !== 'HEAD' && method !== 'DELETE'
  const body = hasBody ? await readRawBody(event) : undefined

  try {
    // raw: preserves the upstream status + headers (including
    // X-Upgrade-Feature / X-Feature-Status that the 402/503 interceptor reads).
    // We forward the bearer; everything else (content-type, etc.) is set by
    // ofetch from the body.
    const response = await $fetch.raw(url, {
      method: method as 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE',
      headers: {
        Authorization: `Bearer ${session.accessToken}`,
        ...(hasBody && event.headers.get('content-type')
          ? { 'content-type': event.headers.get('content-type')! }
          : {})
      },
      body,
      // Pass through error responses (4xx/5xx) so the client gets the real
      // status — including 402 — instead of a generic 500 from ofetch.
      ignoreResponseError: true
    })

    // Mirror upstream status + a curated subset of headers the client cares
    // about. Avoid forwarding hop-by-hop headers (set-cookie, connection).
    setResponseStatus(event, response.status, response.statusText)
    const forward = ['x-upgrade-feature', 'x-feature-status', 'content-type']
    for (const h of forward) {
      const v = response.headers.get(h)
      if (v) {
        setResponseHeader(event, h, v)
      }
    }

    // _data is a parsed object for JSON, a string for text, or a Blob for
    // binary (e.g. student photos). h3 serialises all three correctly — it
    // streams a Blob's bytes with its content-type — so we return it as-is.
    return response._data
  } catch (err: unknown) {
    // Network-level failure (backend down, DNS, etc.) — distinguish from
    // an authoritative upstream error.
    const status = (err as { statusCode?: number }).statusCode ?? 502
    throw createError({
      statusCode: status,
      statusMessage: 'Upstream API call failed'
    })
  }
})
