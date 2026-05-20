// State the 503 interceptor pushes into the global maintenance banner store.
// The backend emits this when a platform operator has *killed* a feature (the
// override kill switch) — distinct from a 402, which means "your tier doesn't
// include this". A kill is temporary and operator-driven, so the UI shows a
// reassuring maintenance banner rather than an upgrade prompt.
//
// Both fields can be null if a malformed 503 omitted them; the banner still
// renders with sensible fallback copy.
export interface FeatureUnavailableContext {
  feature: string | null
  // The admin-authored maintenance message from the override. Shown verbatim
  // when present so operators control the wording users see.
  message: string | null
}
