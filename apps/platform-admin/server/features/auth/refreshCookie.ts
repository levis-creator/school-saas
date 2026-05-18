import type { H3Event } from 'h3'

const COOKIE_NAME = 'soma_platform_refresh'
const MAX_AGE_SECONDS = 60 * 60 * 24 * 7 // 7 days — matches backend refresh-token lifetime.

export function setRefreshCookie(event: H3Event, refreshToken: string) {
  setCookie(event, COOKIE_NAME, refreshToken, {
    httpOnly: true,
    secure: !import.meta.dev,
    sameSite: 'lax',
    path: '/',
    maxAge: MAX_AGE_SECONDS
  })
}

export function clearRefreshCookie(event: H3Event) {
  deleteCookie(event, COOKIE_NAME, { path: '/' })
}

export function readRefreshCookie(event: H3Event): string | undefined {
  return getCookie(event, COOKIE_NAME)
}
