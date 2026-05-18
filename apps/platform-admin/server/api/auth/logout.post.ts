import { clearRefreshCookie } from '~~/server/features/auth/refreshCookie'

export default defineEventHandler((event) => {
  clearRefreshCookie(event)
  setResponseStatus(event, 204)
  return null
})
