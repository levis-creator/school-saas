interface PublicAnnouncement {
  id: string
  severity: 'Info' | 'Warning' | 'Error'
  message: string
  startsAt: string
  endsAt: string | null
}

// Proxy to backend GET /public/announcements?audience=Schools.
//
// Hardcoded audience=Schools because this route is mounted on the school
// dashboard subdomain — admin-targeted announcements must never be exposed
// here even by accident. (The backend also filters server-side, so this is
// defence in depth.)
//
// Errors return an empty array rather than 5xx — a banner failure shouldn't
// take down the dashboard. The client treats null/empty as "no announcements".
export default defineEventHandler(async (event): Promise<PublicAnnouncement[]> => {
  const { apiBase } = useRuntimeConfig(event)
  try {
    return await $fetch<PublicAnnouncement[]>(`${apiBase}/public/announcements`, {
      method: 'GET',
      query: { audience: 'Schools' }
    })
  } catch {
    return []
  }
})
