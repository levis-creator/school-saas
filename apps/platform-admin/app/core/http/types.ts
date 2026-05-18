// The structural type of an authed API client — what useApi() returns and
// what feature gateways accept. Defined once here so the infrastructure layer
// doesn't depend on ofetch's `$Fetch` (whose surface drifts) or import from
// the composables layer (wrong dependency direction).
export type ApiClient = ReturnType<typeof $fetch.create>
