<script setup lang="ts">
import { useSchoolSubscription } from '~/features/platform-subscriptions/composables/useSchoolSubscription'

definePageMeta({
  permission: 'platform.schools.read'
})

const route = useRoute()
const id = computed(() => String(route.params.id))

const {
  data,
  pending,
  error,
  refresh,
  suspendSchool,
  reactivateSchool
} = usePlatformSchool(id)

const canWrite = useCan('platform.schools.write')
const canReadSubscriptions = useCan('platform.subscriptions.read')
const canManageSubscriptions = useCan('platform.subscriptions.write')
const canReadInvoices = useCan('platform.invoices.read')
const canReadFeatures = useCan('platform.features.read')

const {
  data: subscriptionBundle,
  pending: subscriptionPending,
  error: subscriptionError,
  refresh: refreshSubscription,
  changeSubscriptionTier,
  cancelSubscription
} = useSchoolSubscription(id)

const school = computed(() => data.value ?? null)

useSeoMeta({
  title: computed(() => school.value
    ? `${school.value.name} — Soma Platform Admin`
    : 'School — Soma Platform Admin')
})

const showSuspend = ref(false)
const showReactivate = ref(false)
const showChangeTier = ref(false)
const showCancelSub = ref(false)
const busy = ref(false)

async function onSuspend(input: { reason: string }) {
  busy.value = true
  try {
    await suspendSchool(input)
  } finally {
    busy.value = false
  }
}

async function onReactivate() {
  busy.value = true
  try {
    await reactivateSchool()
  } finally {
    busy.value = false
  }
}

const noopChangeTier = (_id: string, _slug: string) => Promise.resolve()
const noopCancel = (_reason: string) => Promise.resolve()
</script>

<template>
  <UDashboardPanel id="school-detail">
    <template #header>
      <UDashboardNavbar :title="school?.name ?? 'School'">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <section class="flex flex-col gap-4">
        <NuxtLink
          to="/schools"
          class="text-xs text-muted hover:text-highlighted flex items-center gap-1 w-fit"
        >
          <UIcon name="i-lucide-chevron-left" class="size-3" />
          All schools
        </NuxtLink>

        <AppLoading v-if="pending && !school" :rows="2" />

        <AppErrorState
          v-else-if="error"
          title="Couldn't load this school"
          :description="String(error)"
          @retry="refresh()"
        />

        <template v-else-if="school">
          <div class="flex items-start justify-between gap-4 flex-wrap">
            <SchoolDetailHeader
              class="flex-1 min-w-0"
              :school="school"
              :can-write="canWrite"
              :busy="busy"
              @suspend="showSuspend = true"
              @reactivate="showReactivate = true"
            />
            <div class="flex items-center gap-2">
              <UButton
                v-if="canReadFeatures"
                :to="`/schools/${school.id}/features`"
                color="neutral"
                variant="outline"
                icon="i-lucide-toggle-left"
                label="Features"
              />
              <ImpersonateButton
                :school-id="school.id"
                :school-name="school.name"
                :subdomain="school.subdomain"
              />
            </div>
          </div>

          <UTabs
            :items="[
              { label: 'Overview', icon: 'i-lucide-info', slot: 'overview' },
              ...(canReadSubscriptions
                ? [{ label: 'Subscription', icon: 'i-lucide-credit-card', slot: 'subscription' }]
                : []),
              { label: 'Members', icon: 'i-lucide-users', slot: 'members' }
            ]"
          >
            <template #overview>
              <SchoolOverviewCard :school="school" />
            </template>
            <template #subscription>
              <section class="flex flex-col gap-4">
                <AppLoading v-if="subscriptionPending && !subscriptionBundle" :rows="2" />

                <AppErrorState
                  v-else-if="subscriptionError"
                  title="Couldn't load subscription"
                  :description="String(subscriptionError)"
                  @retry="refreshSubscription()"
                />

                <AppEmptyState
                  v-else-if="!subscriptionBundle"
                  title="No subscription on file"
                  description="This school doesn't have a subscription record yet."
                  icon="i-lucide-credit-card"
                />

                <template v-else>
                  <SchoolSubscriptionCard
                    :subscription="subscriptionBundle.subscription"
                    :can-manage="canManageSubscriptions"
                    @change-tier="showChangeTier = true"
                    @cancel="showCancelSub = true"
                  />
                  <SchoolRecentInvoicesTable
                    v-if="canReadInvoices"
                    :invoices="subscriptionBundle.recentInvoices"
                    :school-id="school.id"
                  />
                </template>
              </section>
            </template>
            <template #members>
              <AppEmptyState
                title="Members view not yet available"
                description="Membership listing depends on an endpoint that isn't wired yet."
                icon="i-lucide-users"
              />
            </template>
          </UTabs>

          <SuspendSchoolDialog
            v-model:open="showSuspend"
            :school-name="school.name"
            :on-suspend="onSuspend"
          />
          <ReactivateSchoolDialog
            v-model:open="showReactivate"
            :school-name="school.name"
            :on-reactivate="onReactivate"
          />

          <ChangeTierDialog
            v-model:open="showChangeTier"
            :subscription="subscriptionBundle?.subscription ?? null"
            :on-change="(subId, slug) => subscriptionBundle ? changeSubscriptionTier(subId, { tierSlug: slug }) : noopChangeTier(subId, slug)"
          />

          <ReasonDialog
            v-model:open="showCancelSub"
            title="Cancel subscription"
            :description="subscriptionBundle ? `End ${subscriptionBundle.subscription.schoolName}'s subscription. They will need a new one to keep using Soma.` : ''"
            confirm-label="Cancel subscription"
            confirm-color="error"
            success-message="Subscription cancelled"
            :on-confirm="(reason) => subscriptionBundle ? cancelSubscription(subscriptionBundle.subscription.id, { reason }) : noopCancel(reason)"
          />
        </template>
      </section>
    </template>
  </UDashboardPanel>
</template>
