<script setup lang="ts">
import type { PublicEvent } from '@/api/events'
import { useEventList } from '@/composables/useEventList'
import { computed, ref } from 'vue'
import { mainPhoto, photoAlt, photosOf } from '@/utils/eventPhotos'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseDecor from '@/components/base/BaseDecor.vue'
import BaseLightbox from '@/components/base/BaseLightbox.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BasePolaroid from '@/components/base/BasePolaroid.vue'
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
  <main class="termine-seite">
    <div class="termine-container">
      <header class="seitenkopf">
        <div class="kopf-text">
          <span class="bereich-label">
            <span class="label-linie"></span>
            BBS I · SCHÜLERFIRMA
          </span>

          <h1>Unsere <span>Termine.</span></h1>
        </div>

        <p class="beschreibung">
          Ob Märkte, Aktionen oder besondere Veranstaltungen –
          hier erfahrt ihr, wann und wo ihr PRINT&amp;BITE treffen könnt.
        </p>
      </header>

      <section class="termine-bereich" aria-labelledby="termine-titel">
        <div class="bereich-kopf">
          <div>
            <h2 id="termine-titel">Wo ihr uns findet</h2>
          </div>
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
            Aktuell sind keine Termine geplant. Schaut bald wieder vorbei!
          </p>
        </div>
      </section>

      <aside class="archiv-hinweis">
        <div class="archiv-copy">
          <span class="archiv-label">UNSERE ERINNERUNGEN</span>

          <h2>Blick zurück. Neues entdecken.</h2>

          <p>
            Stöbere durch vergangene Veranstaltungen und entdecke,
            was PRINT&BITE bereits erlebt hat.
          </p>
        </div>
        <RouterLink to="/archiv" class="archiv-decoration">
          Archiv entdecken
        </RouterLink>
      </aside>
    </div>

    <BaseLightbox v-model:open="lightboxOpen" :images="lightboxFotos" :title="lightboxTermin?.name ?? ''">
      <template v-if="lightboxTermin" #info>
        <EventInfo :event="lightboxTermin" />
      </template>
    </BaseLightbox>
  </main>
</template>

<style scoped>
/* Loading and error state in place of the list */
.termine-status {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-sm);
}

.termine-seite {
  min-height: 100vh;
  padding: 3rem 7% 5rem;
  background: var(--color-cream);
  color: var(--color-ink);
}

.termine-container {
  width: 100%;
  max-width: 1250px;
  margin: 0 auto;
}

/* Page introduction */

/* Stacked like the other pages: eyebrow, title, intro text below (not beside) the title */
.seitenkopf {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
  margin-bottom: 3rem;
}

.kopf-text {
  max-width: 650px;
}

.bereich-label {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: var(--color-ink);
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
}

.label-linie {
  width: 25px;
  height: 2px;
  background: var(--color-terracotta);
}

.seitenkopf h1 {
  margin: 1rem 0 0;
  color: var(--color-ink);
  font-size: var(--text-2xl);
}

.seitenkopf h1 span {
  display: inline;
  color: var(--color-blue);
}

.beschreibung {
  max-width: 36rem;
  margin: 0;
  color: var(--color-ink);
  font-size: var(--text-md);
  line-height: var(--leading-body);
}

/* Section heading */

.termine-bereich {
  padding-top: 1.5rem;
}

.bereich-kopf {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 2rem;
  margin-bottom: 2rem;
}

.bereich-kopf h2 {
  margin: 0;
  color: var(--color-ink);
  font-size: var(--text-xl);
}


/* Event list */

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

/* Event content */

/* With a photo: date | text | photo (on phones the photo goes on top, see below) */

/* Body font like the front page date badges: Georgia's old-style figures sit too low here */

/* Event details */

/* No events */

.keine-termine {
  padding: 3rem 2rem;
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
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
  margin: 1.2rem 0 0.5rem;
  color: var(--color-ink);
  font-size: var(--text-lg);
}

.keine-termine p {
  max-width: 420px;
  margin: 0 auto;
  color: var(--color-ink);
  font-size: var(--text-sm);
  line-height: var(--leading-body);
}

/* Archive callout */

.archiv-hinweis {
  position: relative;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 2rem;
  max-width: 1350px;
  margin: 5rem auto 0;
  padding: 2.5rem 3rem;
  overflow: hidden;
  border: none;
  border-radius: var(--radius-organic);
  background: var(--color-white);
  color: var(--color-ink);
  box-shadow: var(--shadow-offset) var(--shadow-color);
}

.archiv-copy {
  position: relative;
  z-index: 1;
  max-width: 750px;
}

.archiv-label {
  display: block;
  margin-bottom: 0.8rem;
  color: var(--color-ink);
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
}

.archiv-copy h2 {
  margin: 0;
  font-size: var(--text-xl);
}

.archiv-copy p {
  max-width: 620px;
  margin: 0.8rem 0 0;
  color: var(--color-ink);
  font-size: var(--text-sm);
  line-height: var(--leading-body);
}

.archiv-link {
  display: inline-flex;
  align-items: center;
  gap: 1.5rem;
  margin-top: 1.5rem;
  padding-bottom: 0.6rem;
  border-bottom: 1px solid var(--color-grey);
  color: var(--color-ink);
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
  text-decoration: none;
  transition: gap 0.2s ease;
}

.archiv-link:hover {
  gap: 2.2rem;
}

.archiv-decoration {
  position: relative;
  z-index: 1;
  display: inline-flex;
  flex-shrink: 0;
  align-items: center;
  justify-content: center;
  gap: 0.8rem;
  min-height: 48px;
  padding: 0.65rem 1.1rem;
  border: 2px solid var(--color-ink);
  border-radius: 8px 18px 8px 18px;
  background: var(--color-terracotta);
  color: var(--color-ink);
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
  text-decoration: none;
  transition: transform 0.2s ease, box-shadow 0.2s ease;
}

.archiv-decoration:hover {
  transform: translateY(-3px);
  box-shadow: var(--shadow-offset-pressed) var(--shadow-color);
}

.archiv-decoration:focus-visible {
  outline: 3px solid var(--color-blue);
  outline-offset: 4px;
}

/* Responsive layout */

@media (max-width: 700px) {
  .termine-seite {
    padding: 2.5rem 1.25rem 3.5rem;
  }

  .bereich-kopf {
    align-items: flex-start;
    flex-direction: column;
    gap: 1rem;
  }

  .archiv-hinweis {
    align-items: flex-start;
    flex-direction: column-reverse;
    gap: 1rem;
    margin-top: 2.5rem;
    padding: 1.8rem 1.5rem;
    box-shadow: var(--shadow-offset) var(--shadow-color);
  }

  .archiv-decoration {
    width: 75px;
    height: 75px;
  }

}

@media (prefers-reduced-motion: reduce) {
  .archiv-link {
    transition: none;
  }
}
</style>
