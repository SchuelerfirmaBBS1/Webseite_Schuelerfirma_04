<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { Pencil, Plus } from '@lucide/vue'
import { listPublicEvents, type PublicEvent } from '@/api/events'
import { useAuthStore } from '@/stores/auth'
import { useAdminErrors } from '@/components/admin/useAdminErrors'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseSectionHead from '@/components/base/BaseSectionHead.vue'
import BaseTable, { type TableColumn } from '@/components/base/BaseTable.vue'
import { formatEventWhen } from '@/utils/eventDates'
import EventEditModal from './EventEditModal.vue'

/**
 * Event management: upcoming events (the website's Termine page) and past ones (its archive) as two
 * tables. Every event is public, so the lists come from the public endpoints; an event moves to the
 * archive by itself once it is over. events.create adds, events.update edits (and opens the page),
 * events.delete deletes; the photos follow the images.* permissions inside the modal.
 */
const auth = useAuthStore()
const { messageFor } = useAdminErrors()

const canCreate = computed(() => auth.can('events.create'))

const upcoming = ref<PublicEvent[]>([])
const past = ref<PublicEvent[]>([])
const loading = ref(true)
const loadError = ref('')

const editOpen = ref(false)
const editingId = ref<number | null>(null)

const columns: TableColumn[] = [
  { key: 'image', label: 'Foto', hideLabel: true },
  { key: 'name', label: 'Termin' },
  { key: 'when', label: 'Wann' },
  { key: 'location', label: 'Ort' },
  { key: 'actions', label: 'Aktionen', hideLabel: true, align: 'end' },
]

const groups = computed(() => [
  {
    id: 'upcoming',
    title: 'Kommende Termine',
    intro: 'Stehen auf der Seite Termine, der nächste zuerst.',
    empty: 'Keine kommenden Termine.',
    events: upcoming.value,
  },
  {
    id: 'past',
    title: 'Vergangene Termine',
    intro: 'Stehen mit ihren Fotos im Archiv, der neueste zuerst. Ein Termin kommt automatisch hierher, sobald er vorbei ist.',
    empty: 'Noch keine vergangenen Termine.',
    events: past.value,
  },
])

/** The main photo, else the first one */
const mainImage = (event: PublicEvent) => event.images.find((image) => image.isPrimary) ?? event.images[0] ?? null

async function load() {
  loadError.value = ''
  try {
    const [loadedUpcoming, loadedPast] = await Promise.all([listPublicEvents('upcoming'), listPublicEvents('past')])
    upcoming.value = loadedUpcoming
    past.value = loadedPast
  } catch (error) {
    loadError.value = messageFor(error, 'Die Termine konnten nicht geladen werden.') ?? ''
  } finally {
    loading.value = false
  }
}

function retry() {
  loading.value = true
  void load()
}

function openEditor(eventId: number | null) {
  editingId.value = eventId
  editOpen.value = true
}

onMounted(load)
</script>

<template>
  <div class="events-page">
    <BaseSectionHead>
      <BaseHeading eyebrow="Verwaltung" title="Termine" :level="1">
        <p>
          Jeder Termin steht sofort auf der Webseite. Ist er vorbei, wandert er mit seinen Fotos ins
          Archiv.
        </p>
      </BaseHeading>
      <template v-if="canCreate" #action>
        <BaseButton variant="secondary" :disabled="loading || loadError !== ''" @click="openEditor(null)">
          <BaseIcon :icon="Plus" />
          Termin anlegen
        </BaseButton>
      </template>
    </BaseSectionHead>

    <p v-if="loading" role="status">Lade Termine …</p>

    <div v-else-if="loadError" class="events-page__error">
      <BaseNotice tone="error">{{ loadError }}</BaseNotice>
      <BaseButton variant="secondary" size="sm" @click="retry">Erneut versuchen</BaseButton>
    </div>

    <template v-else>
      <section
        v-for="group in groups"
        :key="group.id"
        class="event-group"
        :aria-labelledby="`events-${group.id}`"
      >
        <div class="event-group__head">
          <h2 :id="`events-${group.id}`" class="event-group__title">{{ group.title }}</h2>
          <p class="event-group__intro">{{ group.intro }}</p>
        </div>

        <BaseTable :columns="columns" :rows="group.events" :row-key="(event) => event.id" :caption="group.title">
          <template #cell-image="{ row }">
            <img v-if="mainImage(row)" :src="mainImage(row)!.url" alt="" class="event-group__thumb" loading="lazy" />
            <span v-else class="event-group__no-image">Kein Foto</span>
          </template>
          <template #cell-name="{ row }">
            <strong>{{ row.name }}</strong>
          </template>
          <template #cell-when="{ row }">{{ formatEventWhen(row) }}</template>
          <template #cell-actions="{ row }">
            <BaseButton variant="secondary" size="sm" @click="openEditor(row.id)">
              <BaseIcon :icon="Pencil" size="sm" />
              Bearbeiten<span class="sr-only">: {{ row.name }}</span>
            </BaseButton>
          </template>
          <template #empty>
            <BaseNotice>{{ group.empty }}</BaseNotice>
          </template>
        </BaseTable>
      </section>
    </template>

    <EventEditModal v-model:open="editOpen" :event-id="editingId" @changed="load" />
  </div>
</template>

<style scoped>
.events-page {
  display: flex;
  flex-direction: column;
  gap: var(--space-lg);
  max-width: var(--container-width);
}

.events-page__error {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-sm);
}

.event-group {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
}

.event-group__head {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
}

.event-group__title {
  font-size: var(--text-xl);
}

.event-group__intro {
  max-width: 36rem;
}

.event-group__thumb {
  width: 4rem;
  aspect-ratio: 1 / 1;
  border-radius: var(--radius-sm);
  background: var(--color-cream);
  object-fit: cover;
}

.event-group__no-image {
  font-size: var(--text-sm);
}
</style>
