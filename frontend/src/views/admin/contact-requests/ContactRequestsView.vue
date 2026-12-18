<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import {
  CONTACT_REQUEST_PAGE_SIZE,
  listContactRequests,
  type ContactRequestStatus,
  type ContactRequestSummary,
} from '@/api/contactRequests'
import { useAdminErrors } from '@/components/admin/useAdminErrors'
import { useAuthStore } from '@/stores/auth'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseTable, { type TableColumn } from '@/components/base/BaseTable.vue'
import ContactEmailBox from './ContactEmailBox.vue'
import ContactRequestModal from './ContactRequestModal.vue'
import { formatDateTime } from '../users/userFormat'

/**
 * Contact requests from the website's form: tab "Neu" (status New) and "Archiv" (status Done),
 * newest first, 20 per page. A click opens the request with its message. Above the list the address
 * that gets the notification mails (only with settings.manage).
 * The UI only uses New and Done (Archivieren / Wiederherstellen); InProgress is not offered.
 */
const auth = useAuthStore()
const { messageFor } = useAdminErrors()

const tabs: { status: ContactRequestStatus; label: string }[] = [
  { status: 'New', label: 'Neu' },
  { status: 'Done', label: 'Archiv' },
]

const status = ref<ContactRequestStatus>('New')
const page = ref(1)
const items = ref<ContactRequestSummary[]>([])
const totalCount = ref(0)
const loading = ref(true)
const loadError = ref('')

const openedId = ref<number | null>(null)
const modalOpen = ref(false)

const pageCount = computed(() => Math.max(1, Math.ceil(totalCount.value / CONTACT_REQUEST_PAGE_SIZE)))

const columns: TableColumn[] = [
  { key: 'createdAt', label: 'Eingegangen' },
  { key: 'name', label: 'Von' },
  { key: 'subject', label: 'Betreff' },
  { key: 'actions', label: 'Aktionen', hideLabel: true, align: 'end' },
]

async function load() {
  loading.value = true
  loadError.value = ''
  try {
    const result = await listContactRequests(status.value, page.value)
    // The last item of a page was archived or deleted: go back one page
    if (result.items.length === 0 && page.value > 1) {
      page.value--
      return load()
    }
    items.value = result.items
    totalCount.value = result.totalCount
  } catch (error) {
    loadError.value = messageFor(error, 'Die Anfragen konnten nicht geladen werden.') ?? ''
  } finally {
    loading.value = false
  }
}

function showTab(next: ContactRequestStatus) {
  if (next === status.value) return
  status.value = next
  page.value = 1
  void load()
}

function goTo(next: number) {
  page.value = next
  void load()
}

function show(request: ContactRequestSummary) {
  openedId.value = request.contactRequestId
  modalOpen.value = true
}

onMounted(load)
</script>

<template>
  <div class="requests-page">
    <BaseHeading eyebrow="Verwaltung" title="Kontaktanfragen." :level="1">
      <p>Nachrichten aus dem Kontaktformular der Webseite. Erledigte Anfragen kommen ins Archiv.</p>
    </BaseHeading>

    <ContactEmailBox v-if="auth.can('settings.manage')" />

    <!-- Tabs as toggle buttons (aria-pressed): one list, two filters -->
    <div class="requests-page__tabs" role="group" aria-label="Anfragen anzeigen">
      <button
        v-for="tab in tabs"
        :key="tab.status"
        type="button"
        class="requests-page__tab"
        :aria-pressed="status === tab.status"
        @click="showTab(tab.status)"
      >
        {{ tab.label }}
      </button>
    </div>

    <p v-if="loading" role="status">Lade Anfragen …</p>

    <div v-else-if="loadError" class="requests-page__error">
      <BaseNotice tone="error">{{ loadError }}</BaseNotice>
      <BaseButton variant="secondary" size="sm" @click="load">Erneut versuchen</BaseButton>
    </div>

    <template v-else>
      <BaseTable
        :columns="columns"
        :rows="items"
        :row-key="(request) => request.contactRequestId"
        :caption="status === 'New' ? 'Neue Kontaktanfragen' : 'Archivierte Kontaktanfragen'"
      >
        <!-- Visitor texts: plain interpolation only, never v-html -->
        <template #cell-createdAt="{ row }">{{ formatDateTime(row.createdAt) }}</template>
        <template #cell-name="{ row }">
          <strong>{{ row.firstName }} {{ row.lastName }}</strong>
          <br />
          <span class="requests-page__email">{{ row.email }}</span>
        </template>
        <template #cell-subject="{ row }">{{ row.subject }}</template>
        <template #cell-actions="{ row }">
          <BaseButton variant="secondary" size="sm" @click="show(row)">
            Öffnen<span class="sr-only">: {{ row.subject }}</span>
          </BaseButton>
        </template>
        <template #empty>
          <BaseNotice>
            {{ status === 'New' ? 'Keine neuen Anfragen.' : 'Das Archiv ist leer.' }}
          </BaseNotice>
        </template>
      </BaseTable>

      <nav v-if="pageCount > 1" class="requests-page__pages" aria-label="Seiten">
        <BaseButton variant="secondary" size="sm" :disabled="page <= 1" @click="goTo(page - 1)">Neuere</BaseButton>
        <span>Seite {{ page }} von {{ pageCount }}</span>
        <BaseButton variant="secondary" size="sm" :disabled="page >= pageCount" @click="goTo(page + 1)">
          Ältere
        </BaseButton>
      </nav>
    </template>

    <ContactRequestModal v-model:open="modalOpen" :request-id="openedId" @changed="load" />
  </div>
</template>

<style scoped>
.requests-page {
  display: flex;
  flex-direction: column;
  gap: var(--space-lg);
  max-width: var(--container-width);
}

.requests-page__error {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-sm);
}

/* Tabs: text buttons with the terracotta underline of the main navigation for the active one */
.requests-page__tabs {
  display: flex;
  gap: var(--space-md);
  border-bottom: 1px solid var(--color-grey);
}

.requests-page__tab {
  position: relative;
  min-height: var(--tap-min);
  padding: 0;
  border: 0;
  background: none;
  font-family: var(--font-body), sans-serif;
  font-weight: var(--weight-bold);
  cursor: pointer;
}

.requests-page__tab::after {
  position: absolute;
  right: 0;
  bottom: -1px;
  left: 0;
  height: 3px;
  background: var(--color-terracotta);
  content: '';
  transform: scaleX(0);
  transition: transform var(--duration-normal) var(--ease-out);
}

.requests-page__tab[aria-pressed='true']::after {
  transform: scaleX(1);
}

.requests-page__email {
  font-size: var(--text-sm);
  overflow-wrap: anywhere;
}

.requests-page__pages {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: center;
  gap: var(--space-sm);
}

@media (prefers-reduced-motion: reduce) {
  .requests-page__tab::after {
    transition: none;
  }
}
</style>
