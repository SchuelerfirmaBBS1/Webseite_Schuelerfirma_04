<script setup lang="ts">
import type { PublicEvent } from '@/api/events'
import { useEventList } from '@/composables/useEventList'
import { computed, ref } from 'vue'
import { mainPhoto, photoAlt, photosOf } from '@/utils/eventPhotos'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseDecor from '@/components/base/BaseDecor.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseLightbox from '@/components/base/BaseLightbox.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BasePolaroid from '@/components/base/BasePolaroid.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import EventInfo from '@/components/events/EventInfo.vue'
import EventMeta from '@/components/events/EventMeta.vue'

/* Upcoming events from the API: not over yet (running ones included), soonest first */
const { events: kommendeTermine, loading, failed, load } = useEventList('upcoming')

/* The event in the lightbox: its photos (main photo first) and the full text below them */
const lightboxOpen = ref(false)
const lightboxTermin = ref<PublicEvent | null>(null)
const lightboxFotos = computed(() =>
  lightboxTermin.value
    ? photosOf(lightboxTermin.value).map((image, index) => ({
        src: image.url,
        alt: photoAlt(image, lightboxTermin.value!, index),
      }))
    : [],
)

function terminZeigen(event: PublicEvent) {
  lightboxTermin.value = event
  lightboxOpen.value = true
}

function openLabel(event: PublicEvent): string {
  const count = event.images.length
  if (count === 0) return `Infos zu ${event.name} ansehen`
  return `${count === 1 ? 'Foto' : `${count} Fotos`} und Infos zu ${event.name} ansehen`
}
</script>

<template>
  <!-- Layout from Micky's redesign: light page head, dark band with the events, the archive note
       on cream below (never dark last: it would merge with the footer). Built on BaseSection, so all
       edges match the header and the other pages -->
  <main id="top" class="termine-seite">
    <BaseSection as="header" tone="cream">
      <BaseHeading :level="1" eyebrow="Unsere Veranstaltungen" title="Unsere" highlight="Termine.">
        <p>
          Ob Märkte, Aktionen oder besondere Veranstaltungen – hier erfahrt ihr,
          wann und wo ihr PRINT&amp;BITE treffen könnt.
        </p>
      </BaseHeading>
    </BaseSection>

    <BaseSection tone="dark" class="termine-bereich" aria-label="Kommende Termine">
      <div class="bereich-kopf">
        <span class="bereich-nummer" aria-hidden="true">01</span>
        <BaseHeading inverse eyebrow="Auf einen Blick" title="Wo ihr uns findet." />
      </div>

      <p v-if="loading" class="termine-status" role="status">Termine werden geladen …</p>

      <div v-else-if="failed" class="termine-status">
        <BaseNotice tone="error">Die Termine konnten gerade nicht geladen werden.</BaseNotice>
        <BaseButton variant="secondary" size="sm" @click="load">Erneut versuchen</BaseButton>
      </div>

      <!-- Polaroids like on the front page: a click shows the photos (if any) and the full text -->
      <div v-else-if="kommendeTermine.length > 0" class="termine-liste">
        <BasePolaroid
          v-for="(event, i) in kommendeTermine"
          :key="event.id"
          :title="event.name"
          :date="event.startDate"
          :description="event.description ?? undefined"
          :src="mainPhoto(event)?.url"
          :alt="mainPhoto(event) ? photoAlt(mainPhoto(event)!, event, 0) : ''"
          :photo-count="event.images.length"
          :tilt="i % 2 === 0 ? 'left' : 'right'"
          :open-label="openLabel(event)"
          @open="terminZeigen(event)"
        >
          <EventMeta :event="event" />
        </BasePolaroid>
      </div>

      <div v-else class="keine-termine">
        <!-- The salt crumbs, as on the front page when no events are planned -->
        <BaseDecor kind="salt" class="leer-krumen" />

        <h3>Im Moment ist es ruhig.</h3>
        <p>
          Aktuell sind keine Veranstaltungen geplant. Schaut bald wieder vorbei – neue Termine folgen!
        </p>
      </div>
    </BaseSection>

    <BaseSection tone="cream">
      <aside class="archiv-hinweis">
        <BaseHeading eyebrow="Unsere Erinnerungen" title="Blick zurück." highlight="Neues entdecken.">
          <p>
            Was haben wir bereits erlebt? Stöbert durch vergangene Veranstaltungen
            und entdeckt die Geschichte von PRINT&amp;BITE.
          </p>
        </BaseHeading>
        <BaseButton variant="primary" to="/archiv" class="archiv-button">Archiv entdecken</BaseButton>
      </aside>

      <BaseButton variant="text" href="#top" class="nach-oben">Zurück zum Anfang</BaseButton>
    </BaseSection>

    <BaseLightbox v-model:open="lightboxOpen" :images="lightboxFotos" :title="lightboxTermin?.name ?? ''">
      <template v-if="lightboxTermin" #info>
        <EventInfo :event="lightboxTermin" />
      </template>
    </BaseLightbox>
  </main>
</template>

<style scoped>
/* Head of the dark band: round number badge beside the heading, a faint line below */
.bereich-kopf {
  display: flex;
  align-items: center;
  gap: var(--space-sm);
  margin-bottom: var(--space-lg);
  padding-bottom: var(--space-md);
  border-bottom: 1px solid color-mix(in srgb, var(--color-white) 15%, transparent);
}

.bereich-nummer {
  display: grid;
  flex-shrink: 0;
  width: 3rem;
  height: 3rem;
  place-items: center;
  border-radius: 50%;
  background: var(--color-terracotta);
  color: var(--color-ink);
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
}

/* Loading and error state in place of the list */
.termine-status {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-sm);
}

/* BasePolaroid cards, big: one per row on phones, two side by side from 48rem (user 2026-12-17);
   gap and padding leave room for the tilt and the sheet behind */
.termine-liste {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: var(--space-lg);
  padding: var(--space-xs);
}

@media (min-width: 48rem) {
  .termine-liste {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

/* No events: a white note on the dark band */
.keine-termine {
  padding: var(--space-xl) var(--space-lg);
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
  color: var(--color-ink);
  text-align: center;
}

/* Same size as on the front page (between BaseDecor sm and md on purpose, user 2026-12-16) */
.leer-krumen {
  display: block;
  width: 3rem;
  height: 3rem;
  margin: 0 auto var(--space-sm);
}

.keine-termine h3 {
  margin: 0 0 var(--space-xs);
  font-size: var(--text-lg);
}

.keine-termine p {
  max-width: 28rem;
  margin: 0 auto;
  font-size: var(--text-sm);
  line-height: var(--leading-body);
}

/* Archive note: white card with the offset shadow; text and button side by side from 48rem */
.archiv-hinweis {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-md);
  padding: var(--space-lg);
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
  box-shadow: var(--shadow-offset) var(--shadow-color);
}

@media (min-width: 48rem) {
  .archiv-hinweis {
    flex-direction: row;
    align-items: center;
    justify-content: space-between;
  }

  .archiv-button {
    flex-shrink: 0;
  }
}

.nach-oben {
  margin-top: var(--space-lg);
}
</style>
