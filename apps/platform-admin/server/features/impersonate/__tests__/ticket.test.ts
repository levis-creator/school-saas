import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { signTicket, verifyTicket } from '../ticket'
import { _resetTicketStore, consumeJti } from '../ticketStore'
import type { TicketPayload } from '../types'

const SECRET = 'test-secret-keep-this-long-enough'

function tokenPayload(): TicketPayload['token'] {
  return {
    accessToken: 'school-jwt-xyz',
    expiresAt: new Date(Date.now() + 15 * 60 * 1000).toISOString(),
    schoolId: 'sch_1',
    userId: 'usr_42',
    platformUserId: 'plat_99'
  }
}

describe('ticket sign/verify', () => {
  it('round-trips a token through signTicket → verifyTicket', async () => {
    const { ticket } = await signTicket({ token: tokenPayload() }, SECRET)
    const decoded = await verifyTicket(ticket, SECRET)
    expect(decoded).not.toBeNull()
    expect(decoded?.token.accessToken).toBe('school-jwt-xyz')
    expect(decoded?.token.schoolId).toBe('sch_1')
    expect(typeof decoded?.jti).toBe('string')
    expect(typeof decoded?.exp).toBe('number')
  })

  it('rejects a ticket signed with a different secret (tamper resistance)', async () => {
    const { ticket } = await signTicket({ token: tokenPayload() }, SECRET)
    await expect(verifyTicket(ticket, 'different-secret-also-long-enough')).resolves.toBeNull()
  })

  it('rejects a payload tampered after signing', async () => {
    const { ticket } = await signTicket({ token: tokenPayload() }, SECRET)
    const [body, mac] = ticket.split('.') as [string, string]
    // Flip a byte in the payload — the HMAC won't match anymore.
    const tampered = body.slice(0, -1) + (body.at(-1) === 'A' ? 'B' : 'A')
    await expect(verifyTicket(`${tampered}.${mac}`, SECRET)).resolves.toBeNull()
  })

  it('rejects malformed tickets', async () => {
    await expect(verifyTicket('no-dot-here', SECRET)).resolves.toBeNull()
    await expect(verifyTicket('', SECRET)).resolves.toBeNull()
    await expect(verifyTicket('one.two.three', SECRET)).resolves.toBeNull()
  })

  it('rejects an expired ticket', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true })
    try {
      const start = new Date('2026-05-13T10:00:00Z')
      vi.setSystemTime(start)
      const { ticket } = await signTicket({ token: tokenPayload() }, SECRET)

      // Ticket TTL is 10s; advance past it.
      vi.setSystemTime(new Date(start.getTime() + 15_000))
      await expect(verifyTicket(ticket, SECRET)).resolves.toBeNull()
    } finally {
      vi.useRealTimers()
    }
  })
})

describe('ticket store (single-use enforcement)', () => {
  beforeEach(() => _resetTicketStore())
  afterEach(() => _resetTicketStore())

  it('first consume of a jti succeeds', () => {
    const exp = Math.floor(Date.now() / 1000) + 10
    expect(consumeJti('jti-1', exp)).toBe(true)
  })

  it('second consume of the same jti fails', () => {
    const exp = Math.floor(Date.now() / 1000) + 10
    expect(consumeJti('jti-1', exp)).toBe(true)
    expect(consumeJti('jti-1', exp)).toBe(false)
  })

  it('GCs expired entries so memory does not grow without bound', () => {
    vi.useFakeTimers()
    try {
      const start = new Date('2026-05-13T10:00:00Z')
      vi.setSystemTime(start)
      const exp = Math.floor(start.getTime() / 1000) + 5
      consumeJti('jti-old', exp)

      // Past the expiry — the GC pass on the next call should let us re-use
      // the jti (which is fine because the ticket itself is also expired).
      vi.setSystemTime(new Date(start.getTime() + 10_000))
      expect(consumeJti('jti-old', Math.floor(Date.now() / 1000) + 10)).toBe(true)
    } finally {
      vi.useRealTimers()
    }
  })
})
