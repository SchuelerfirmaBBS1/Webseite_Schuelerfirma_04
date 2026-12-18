<script setup lang="ts">
import { computed, ref } from 'vue'
import { Images, Search } from '@lucide/vue'
import type { PublicEvent } from '@/api/events'
import { useEventList } from '@/composables/useEventList'
import { parseLocalDate } from '@/utils/eventDates'
import { mainPhoto, photoAlt, photosOf } from '@/utils/eventPhotos'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseLightbox from '@/components/base/BaseLightbox.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BasePolaroid from '@/components/base/BasePolaroid.vue'
import EventInfo from '@/components/events/EventInfo.vue'
import EventMeta from '@/components/events/EventMeta.vue'

/*
 * The archive: past events from the API (most recent first), one polaroid per event with its main
 * photo, like on Termine and the front page. A click shows all photos and the full text in the
 * lightbox. An event lands here by itself once it is over.
 */
const { events: vergangeneTermine, loading, failed, load } = useEventList('past')

const tagUndMonat = new Intl.DateTimeFormat('de-DE', { day: 'numeric', month: 'long' })

/* "5. Dezember", for several days "5. Dezember bis 7. Dezember" (for the search) */
function datum(event: PublicEvent): string {
  const start = tagUndMonat.format(parseLocalDate(event.startDate))
  if (event.endDate === null || event.endDate === event.startDate) return start
  return `${start} bis ${tagUndMonat.format(parseLocalDate(event.endDate))}`
}

const jahr = (event: PublicEvent) => parseLocalDate(event.startDate).getFullYear()

const suche = ref('')
const ausgewaehltesJahr = ref('Alle')

const jahre = computed(() => [
  'Alle',
  ...[...new Set(vergangeneTermine.value.map((event) => String(jahr(event))))].sort(
    (a, b) => Number(b) - Number(a),
  ),
])

const gefilterteTermine = computed(() => {
  const suchbegriff = suche.value.toLowerCase().trim()

  return vergangeneTermine.value.filter((event) => {
    const passtZumJahr = ausgewaehltesJahr.value === 'Alle' || String(jahr(event)) === ausgewaehltesJahr.value

    const passtZurSuche =
      !suchbegriff ||
      [event.name, event.description ?? '', event.location, datum(event)].some((text) =>
        text.toLowerCase().includes(suchbegriff),
      )

    return passtZumJahr && passtZurSuche
  })
})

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
  <main class="archiv-seite">
    <div class="archiv-container">
      <header class="seitenkopf">
        <div class="archiv-kopftext">
          <span class="bereich-label">
            <span class="label-linie"></span>
            RÜCKBLICKE & VERANSTALTUNGEN
          </span>

          <h1><span>Unser</span> <span>Archiv.</span></h1>
        </div>
      </header>

      <section class="archiv-bereich" aria-label="Bildergalerie">
        <div class="bereich-kopf">
          <span v-if="!loading && !failed" class="ergebnis-anzahl" aria-live="polite">
            {{ gefilterteTermine.length }}
            {{ gefilterteTermine.length === 1 ? 'Beitrag gefunden' : 'Beiträge gefunden' }}
          </span>
        </div>

        <div class="filter-bereich">
          <label class="suchfeld">
            <span class="filter-label">Archiv durchsuchen</span>

            <span class="suchfeld-eingabe">
              <BaseIcon :icon="Search" size="sm" />

              <input
                v-model="suche"
                type="search"
                placeholder="Suchbegriff eingeben"
                aria-label="Archiv durchsuchen"
              />
            </span>
          </label>

          <label class="jahresfilter">
            <span class="filter-label">Jahr auswählen</span>

            <select v-model="ausgewaehltesJahr" aria-label="Nach Jahr filtern">
              <option v-for="jahr in jahre" :key="jahr" :value="jahr">
                {{ jahr === 'Alle' ? 'Alle Jahre' : jahr }}
              </option>
            </select>
          </label>
        </div>

        <p v-if="loading" class="archiv-status" role="status">Archiv wird geladen …</p>

        <div v-else-if="failed" class="archiv-status">
          <BaseNotice tone="error">Das Archiv konnte gerade nicht geladen werden.</BaseNotice>
          <BaseButton variant="secondary" size="sm" @click="load">Erneut versuchen</BaseButton>
        </div>

        <div v-else-if="vergangeneTermine.length === 0" class="leerzustand">
          <h3>Noch keine Rückblicke</h3>
          <p>Sobald unsere ersten Termine vorbei sind, findet ihr sie hier mit ihren Fotos.</p>
        </div>

        <div v-else-if="gefilterteTermine.length" class="bilderraster">
          <BasePolaroid
            v-for="(event, i) in gefilterteTermine"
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

        <div v-else class="leerzustand">
          <div class="leer-icon">
            <BaseIcon :icon="Images" size="lg" />
          </div>

          <h3>Keine Beiträge gefunden</h3>
          <p>Versuche es mit einem anderen Suchbegriff oder Jahr.</p>

          <button
            class="filter-zuruecksetzen"
            type="button"
            @click="suche = ''; ausgewaehltesJahr = 'Alle'"
          >
            Filter zurücksetzen
          </button>
        </div>
      </section>

      <aside class="archiv-hinweis">
        <div class="hinweis-text">
          <span class="bereich-label">AUSBLICK</span>
          <h2>Und was kommt als Nächstes?</h2>
          <p>
            Entdecke unsere kommenden Veranstaltungen und erfahre,
            wo du PRINT&amp;BITE als Nächstes treffen kannst.
          </p>
        </div>

        <RouterLink to="/termine" class="hinweis-link">
          Alle Termine ansehen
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
.archiv-seite {
  min-height: 100vh;
  padding: 3rem 7% 5rem;
  background: var(--color-cream);
  color: var(--color-ink);
}

.archiv-container {
  width: 100%;
  max-width: 1250px;
  margin: 0 auto;
}

/* Page introduction */

.seitenkopf h1 {
  margin: 1rem 0 0;
  color: var(--color-ink);
  font-size: var(--text-2xl);
}
.seitenkopf h1 span:first-child {
  color: var(--color-ink);
}

.seitenkopf h1 span:last-child {
  color: var(--color-blue);
}
.archiv-kopftext {
  max-width: 750px;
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
  color: var(--color-blue);
}

.kopf-beschreibung {
  max-width: 370px;
  margin: 0 0 0.3rem;
  color: var(--color-ink);
  font-size: var(--text-md);
  line-height: var(--leading-body);
}

/* Gallery and result count */

.archiv-bereich {
  padding-top: 1.5rem;
}

.bereich-kopf {
  display: flex;
  justify-content: flex-end;
  margin-bottom: 1.3rem;
}

.ergebnis-anzahl {
  padding: 8px 13px;
  border: 1px solid var(--color-grey);
  border-radius: 30px;
  color: var(--color-blue);
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
}

/* Filters */

.filter-bereich {
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(220px, 260px);
  align-items: end;
  gap: 20px;
  margin-bottom: 2rem;
}

.suchfeld,
.jahresfilter {
  display: flex;
  min-width: 0;
  flex-direction: column;
  gap: 8px;
}

.filter-label {
  color: var(--color-ink);
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
}

.suchfeld-eingabe {
  display: flex;
  min-height: 54px;
  align-items: center;
  gap: 12px;
  padding: 0 16px;
  border: 1px solid var(--color-grey);
  border-radius: var(--radius-pill);
  background: var(--color-white);
  transition: border-color 0.2s ease, box-shadow 0.2s ease;
}

.suchfeld-eingabe:focus-within {
  border-color: var(--color-blue);
  box-shadow: 0 0 0 3px color-mix(in srgb, var(--color-blue) 18%, transparent);
}

.suchfeld input {
  width: 100%;
  min-width: 0;
  min-height: 50px;
  border: none;
  outline: none;
  background: transparent;
  color: var(--color-ink);
  font: inherit;
  font-size: var(--text-md);
}

.suchfeld input::placeholder {
  color: var(--color-placeholder);
  opacity: 1;
}

.jahresfilter select {
  width: 100%;
  min-height: 54px;
  /* Room for the round ends: text and arrow stay clear of the curve */
  padding: 0 calc(var(--space-md) + var(--space-sm)) 0 var(--space-md);
  border: 1px solid var(--color-grey);
  border-radius: var(--radius-pill);
  outline: none;
  /* The native arrow sits on the very edge (in the curve); the BaseSelect chevron instead, further in */
  appearance: none;
  background-color: var(--color-white);
  background-image:
    linear-gradient(45deg, transparent 50%, var(--color-ink) 50%),
    linear-gradient(135deg, var(--color-ink) 50%, transparent 50%);
  background-position:
    right 1.9rem center,
    right 1.5rem center;
  background-size: 0.4rem 0.4rem;
  background-repeat: no-repeat;
  color: var(--color-ink);
  font: inherit;
  font-size: var(--text-md);
  cursor: pointer;
}

.jahresfilter select:focus-visible {
  border-color: var(--color-blue);
  box-shadow: 0 0 0 3px color-mix(in srgb, var(--color-blue) 18%, transparent);
}

/* Gallery cards */

/* BasePolaroid cards, big: one per row on phones, two side by side from 48rem (user 2026-12-17);
   gap and padding leave room for the tilt and the sheet behind */
.bilderraster {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: var(--space-lg);
  padding: var(--space-xs);
}

@media (min-width: 48rem) {
  .bilderraster {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

/* Event without photos yet: a calm area with a short note instead of an empty frame */

/* Empty state */

.leerzustand {
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: 65px 20px;
  border: 1px dashed var(--color-grey);
  border-radius: var(--radius-organic);
  background: var(--color-white);
  text-align: center;
}

.leer-icon {
  display: grid;
  width: 52px;
  height: 52px;
  place-items: center;
  border-radius: 45% 55% 50% 50%;
  background: var(--color-cream);
  color: var(--color-blue);
}

.leerzustand h3 {
  margin: 20px 0 8px;
  font-size: var(--text-lg);
}

.leerzustand p {
  margin: 0;
  color: var(--color-ink);
  font-size: var(--text-sm);
  line-height: var(--leading-body);
}

.filter-zuruecksetzen {
  min-height: 48px;
  margin-top: 22px;
  padding: 10px 18px;
  border: 1px solid var(--color-blue);
  border-radius: 8px 18px 8px 18px;
  background: transparent;
  color: var(--color-blue);
  font: inherit;
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
  cursor: pointer;
}

.filter-zuruecksetzen:hover {
  background: var(--color-blue);
  color: var(--color-white);
}

.filter-zuruecksetzen:focus-visible,
.hinweis-link:focus-visible {
  outline: 3px solid var(--color-blue);
  outline-offset: 4px;
}

/* Bottom callout */

.archiv-hinweis {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 2rem;
  margin-top: 3.5rem;
  padding: 2.2rem 2.4rem;
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
}

.hinweis-text {
  flex: 1;
}

.hinweis-text h2 {
  margin: 0.7rem 0 0.5rem;
  color: var(--color-ink);
  font-size: var(--text-xl);
}

.hinweis-text p {
  max-width: 500px;
  margin: 0;
  color: var(--color-ink);
  font-size: var(--text-sm);
  line-height: var(--leading-body);
}

.hinweis-link {
  display: inline-flex;
  min-height: 50px;
  align-items: center;
  justify-content: center;
  gap: 12px;
  flex-shrink: 0;
  padding: 13px 20px;
  border: 1px solid var(--color-blue);
  border-radius: 8px 18px 8px 18px;
  background: var(--color-blue);
  color: var(--color-white);
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
  text-decoration: none;
  transition: background 0.2s ease, transform 0.2s ease;
}

.hinweis-link:hover {
  background: var(--color-ink);
  transform: translateY(-2px);
}

/* Lightbox */

/* Loading and error state in place of the cards */
.archiv-status {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-sm);
}

/* Responsive */

@media (max-width: 850px) {
  .archiv-seite {
    padding: 3rem 6% 4rem;
  }

  .seitenkopf {
    align-items: flex-start;
    flex-direction: column;
    gap: 1rem;
    margin-bottom: 2rem;
  }

  .kopf-beschreibung {
    max-width: 550px;
  }

  .archiv-hinweis {
    align-items: flex-start;
    flex-direction: column;
    gap: 1.3rem;
  }
}

@media (max-width: 600px) {
  .archiv-seite {
    padding: 2.5rem 1.25rem 3.5rem;
  }

  .seitenkopf {
    margin-bottom: 1.8rem;
  }

  .kopf-beschreibung {
    margin: 0;
  }

  .bereich-kopf {
    align-items: center;
  }

  .filter-bereich {
    grid-template-columns: 1fr;
    gap: 16px;
    margin-bottom: 1.5rem;
  }

  .archiv-hinweis {
    margin-top: 2.5rem;
    padding: 1.5rem 1.2rem;
  }

  .hinweis-link {
    width: 100%;
  }
}

@media (prefers-reduced-motion: reduce) {
  .archiv-seite *,
  .archiv-seite *::before,
  .archiv-seite *::after {
    scroll-behavior: auto !important;
    transition-duration: 0.01ms !important;
    animation-duration: 0.01ms !important;
    animation-iteration-count: 1 !important;
  }
}
</style>
