<script setup lang="ts">
definePageMeta({
  middleware: ['owner-only']
})

useSeoMeta({
  title: 'Custom domain — Soma'
})

// Static CTA. We deliberately don't ship a self-service flow yet — auto-TLS,
// DNS verification, and alias-aware tenant resolution are multi-day work
// items we're deferring until a Pro customer actually requests setup. Today
// this page just confirms the tier entitlement and tells the school how to
// kick things off via support.
const { data: session } = useSchoolSession()

const hasFeature = computed(() => session.value?.features?.includes('feature:custom_domain') ?? false)

const contactEmail = 'success@soma.co.ke'
const contactSubject = 'Custom domain setup request'
const mailto = computed(() => {
  const body = [
    'Hi Soma team,',
    '',
    'We\'d like to set up a custom domain for our school.',
    '',
    'School ID: ' + (session.value?.schoolId ?? '(unknown)'),
    'Preferred domain: '
  ].join('\n')
  return `mailto:${contactEmail}?subject=${encodeURIComponent(contactSubject)}&body=${encodeURIComponent(body)}`
})
</script>

<template>
  <UDashboardPanel id="custom-domain">
    <template #header>
      <UDashboardNavbar title="Custom domain">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <div class="flex flex-col gap-6 max-w-2xl">
        <UCard>
          <template #header>
            <div class="flex items-center gap-3">
              <UIcon name="i-lucide-globe" class="size-5 text-primary" />
              <div>
                <h2 class="text-base font-semibold text-highlighted">
                  Host Soma on a domain you own
                </h2>
                <p class="text-sm text-muted">
                  Replace <code class="font-mono text-xs">your-school.soma.co.ke</code> with
                  something like <code class="font-mono text-xs">portal.yourschool.ac.ke</code>.
                </p>
              </div>
            </div>
          </template>

          <div v-if="hasFeature" class="flex flex-col gap-4">
            <UAlert
              color="success"
              variant="soft"
              icon="i-lucide-check-circle"
              title="Included in your current plan"
              description="Email our success team to get started. Setup typically takes 1–2 business days and includes a free TLS certificate."
            />
            <ul class="text-sm text-muted space-y-2 list-disc pl-5">
              <li>You'll need access to add a DNS record at your domain registrar.</li>
              <li>Your dashboard URL changes once the domain is live — existing bookmarks keep working as a redirect.</li>
              <li>TLS certificates are renewed automatically; nothing to manage on your side.</li>
            </ul>
            <div>
              <UButton
                :to="mailto"
                target="_blank"
                icon="i-lucide-mail"
                color="primary"
              >
                Email us to set up
              </UButton>
            </div>
          </div>

          <div v-else class="flex flex-col gap-4">
            <UAlert
              color="warning"
              variant="soft"
              icon="i-lucide-lock"
              title="Available on the Pro plan"
              description="Custom domains aren't included in your current tier. Upgrade to unlock this feature."
            />
            <div>
              <UButton
                to="/billing/upgrade?feature=feature:custom_domain"
                icon="i-lucide-arrow-up-circle"
                color="primary"
              >
                View Pro plan
              </UButton>
            </div>
          </div>
        </UCard>
      </div>
    </template>
  </UDashboardPanel>
</template>
