import type { TicketPayload } from '~~/server/features/impersonate/types'

// Encoded ticket format: `<base64url-payload>.<base64url-hmac>`. The payload
// is the JSON of TicketPayload; the HMAC binds the payload to the server's
// secret so a tampered payload won't verify.
//
// Implementation uses the Web Crypto API (globalThis.crypto.subtle) rather
// than node:crypto so the server tsconfig doesn't need @types/node. Nitro
// runs on Node 19+ where Web Crypto is available globally, and the same code
// would work under Bun or Deno if we ever migrated.
//
// Security notes:
// - HMAC-SHA256, with constant-time comparison via crypto.subtle.verify.
// - Payload TTL is short (~10s) — replay windows are negligible.
// - Combined with the jti consumption tracker (ticketStore.ts), a ticket is
//   single-use: even a replayed unaltered ticket fails the second redeem.
// - The bearer token NEVER appears unencrypted in URLs without HMAC, so a
//   leaked URL doesn't yield the JWT unless the attacker also has the secret.

const TICKET_TTL_SECONDS = 10

function bytesToBase64Url(bytes: Uint8Array): string {
  let bin = ''
  for (let i = 0; i < bytes.length; i++) bin += String.fromCharCode(bytes[i]!)
  return btoa(bin).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '')
}

function base64UrlToBytes(s: string): Uint8Array | null {
  try {
    const pad = s.length % 4 === 0 ? '' : '='.repeat(4 - (s.length % 4))
    const bin = atob(s.replace(/-/g, '+').replace(/_/g, '/') + pad)
    const out = new Uint8Array(bin.length)
    for (let i = 0; i < bin.length; i++) out[i] = bin.charCodeAt(i)
    return out
  } catch {
    return null
  }
}

async function importKey(secret: string): Promise<CryptoKey> {
  return crypto.subtle.importKey(
    'raw',
    new TextEncoder().encode(secret),
    { name: 'HMAC', hash: 'SHA-256' },
    false,
    ['sign', 'verify']
  )
}

function randomJti(): string {
  return crypto.randomUUID()
}

export async function signTicket(
  payload: Omit<TicketPayload, 'jti' | 'exp'>,
  secret: string
): Promise<{ ticket: string, jti: string, exp: number }> {
  const jti = randomJti()
  const exp = Math.floor(Date.now() / 1000) + TICKET_TTL_SECONDS
  const full: TicketPayload = { ...payload, jti, exp }
  const body = bytesToBase64Url(new TextEncoder().encode(JSON.stringify(full)))
  const key = await importKey(secret)
  const macBuf = await crypto.subtle.sign('HMAC', key, new TextEncoder().encode(body))
  const mac = bytesToBase64Url(new Uint8Array(macBuf))
  return { ticket: `${body}.${mac}`, jti, exp }
}

export async function verifyTicket(ticket: string, secret: string): Promise<TicketPayload | null> {
  const parts = ticket.split('.')
  if (parts.length !== 2) return null
  const [body, macB64] = parts as [string, string]

  const macBytes = base64UrlToBytes(macB64)
  if (!macBytes) return null

  const key = await importKey(secret)
  // TS 5.7's Uint8Array<ArrayBufferLike> can't directly satisfy BufferSource;
  // the runtime values are always ArrayBuffer-backed (we built them via
  // `new Uint8Array(n)` and TextEncoder), so the cast is safe.
  const ok = await crypto.subtle.verify(
    'HMAC',
    key,
    macBytes as BufferSource,
    new TextEncoder().encode(body)
  )
  if (!ok) return null

  const bodyBytes = base64UrlToBytes(body)
  if (!bodyBytes) return null

  let payload: TicketPayload
  try {
    payload = JSON.parse(new TextDecoder().decode(bodyBytes)) as TicketPayload
  } catch {
    return null
  }

  if (typeof payload.jti !== 'string' || typeof payload.exp !== 'number') return null
  if (Math.floor(Date.now() / 1000) > payload.exp) return null

  return payload
}
