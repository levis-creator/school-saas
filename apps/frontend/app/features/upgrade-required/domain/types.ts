// State the 402 interceptor pushes into the global modal store. `feature`
// can be null if a malformed 402 response omitted both the header and the
// body field — the modal still renders, just without a specific feature name.
export interface UpgradeRequiredContext {
  feature: string | null
  // Where the modal CTA navigates. Defaults to the backend-suggested
  // upgrade_url, which today is /billing/upgrade.
  upgradeUrl: string
}

// Light human-friendly mapping for feature codes the backend uses. Keep in
// sync with apps/backend/src/Soma.Common/Features/SomaFeatures.cs as new
// gated features ship. Falls back to the raw code if not listed — better
// than crashing on a code we haven't humanised yet.
export const FEATURE_LABELS: Record<string, string> = {
  'feature:bulk_sms': 'Bulk SMS',
  'feature:advanced_analytics': 'Advanced analytics',
  'feature:report_cards_pdf': 'Report-card PDFs',
  'feature:whatsapp': 'WhatsApp integration',
  'feature:api_access': 'API access',
  'feature:custom_domain': 'Custom domain'
}

export function featureLabel(code: string | null): string {
  if (!code) return 'This feature'
  return FEATURE_LABELS[code] ?? code.replace(/^feature:/, '').replace(/_/g, ' ')
}
