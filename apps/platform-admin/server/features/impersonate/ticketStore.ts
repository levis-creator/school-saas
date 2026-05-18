// In-memory jti tracker enforcing single-use redemption of impersonation
// tickets. Stores only the jti string + expiry; never the token payload.
//
// MVP scope: single-instance only. When the admin app scales horizontally,
// swap this for a Redis SETNX with the same key + TTL — same semantics, just
// shared state. Until then, sticky sessions on the load balancer would also
// work but require ops change; Redis is the right destination.
//
// Idle entries past their expiry are GC'd on each call (cheap; the map stays
// small because tickets only live for seconds).

interface Entry {
  exp: number // unix seconds
}

const consumed = new Map<string, Entry>()

function gc(now: number): void {
  for (const [jti, entry] of consumed) {
    if (entry.exp <= now) consumed.delete(jti)
  }
}

// Returns true if the jti was unused (and is now marked consumed); false if
// it was already redeemed.
export function consumeJti(jti: string, exp: number): boolean {
  const now = Math.floor(Date.now() / 1000)
  gc(now)
  if (consumed.has(jti)) return false
  consumed.set(jti, { exp })
  return true
}

// Test helper. Resets state so each test runs in isolation.
export function _resetTicketStore(): void {
  consumed.clear()
}
