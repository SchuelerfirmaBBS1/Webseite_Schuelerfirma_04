<script setup lang="ts">
import { computed, ref } from 'vue'
import { Images, Search } from '@lucide/vue'
import type { PublicEvent } from '@/api/events'
import { useEventList } from '@/composables/useEventList'
import { parseLocalDate } from '@/utils/eventDates'
import { mainPhoto, photoAlt, photosOf } from '@/utils/eventPhotos'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseLightbox from '@/components/base/BaseLightbox.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BasePolaroid from '@/components/base/BasePolaroid.vue'
import BaseSection from '@/components/base/BaseSection.vue'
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
  <!-- Layout from Micky's redesign, as on Termine: light page head, dark band with filter and
       polaroids, the note to Termine on cream below. Built on BaseSection, so all edges match -->
  <main id="top" class="archiv-seite">
    <BaseSection as="header" tone="cream">
      <BaseHeading :level="1" eyebrow="Rückblicke &amp; Veranstaltungen" title="Unser" highlight="Archiv.">
        <p>Einblicke in unsere vergangenen Veranstaltungen und gemeinsamen Momente.</p>
      </BaseHeading>
    </BaseSection>

    <BaseSection tone="dark" class="archiv-bereich" aria-label="Bildergalerie">
      <div class="bereich-kopf">
        <div class="bereich-titel">
          <span class="bereich-nummer" aria-hidden="true">01</span>
          <BaseHeading inverse eyebrow="Unsere Erinnerungen" title="Einblicke &amp; Rückblicke." />
        </div>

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
        <h3>Noch keine Rückblicke.</h3>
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

        <h3>Keine Beiträge gefunden.</h3>
        <p>Versuche es mit einem anderen Suchbegriff oder Jahr.</p>

        <BaseButton
          variant="secondary"
          size="sm"
          class="filter-zuruecksetzen"
          @click="suche = ''; ausgewaehltesJahr = 'Alle'"
        >
          Filter zurücksetzen
        </BaseButton>
      </div>
    </BaseSection>

    <BaseSection tone="cream">
      <aside class="archiv-hinweis">
        <BaseHeading eyebrow="Bleib auf dem Laufenden" title="Was steht als Nächstes an?">
          <p>Entdecke unsere kommenden Termine und erfahre, wo du uns als Nächstes treffen kannst.</p>
        </BaseHeading>
        <BaseButton variant="primary" to="/termine" class="hinweis-button">Zu unseren Terminen</BaseButton>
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
/* Head of the dark band: round number badge beside the heading, the result count on the right,
   a faint line below */
.bereich-kopf {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-sm);
  margin-bottom: var(--space-lg);
  padding-bottom: var(--space-md);
  border-bottom: 1px solid color-mix(in srgb, var(--color-white) 15%, transparent);
}

.bereich-titel {
  display: flex;
  align-items: center;
  gap: var(--space-sm);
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

.ergebnis-anzahl {
  padding: var(--space-xs) var(--space-sm);
  border: 1px solid var(--color-line);
  border-radius: var(--radius-pill);
  color: var(--color-highlight);
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
}

/* Filters: stacked on phones, search and year side by side from 48rem */
.filter-bereich {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  align-items: end;
  gap: var(--space-sm);
  margin-bottom: var(--space-lg);
}

@media (min-width: 48rem) {
  .filter-bereich {
    grid-template-columns: minmax(0, 1fr) minmax(14rem, 16rem);
    gap: var(--space-md);
  }
}

.filter-label {
  color: var(--color-fg);
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
}

.suchfeld,
.jahresfilter {
  display: flex;
  min-width: 0;
  flex-direction: column;
  gap: 8px;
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

.leer-icon {
  display: grid;
  width: 52px;
  height: 52px;
  place-items: center;
  border-radius: 45% 55% 50% 50%;
  background: var(--color-cream);
  color: var(--color-blue);
}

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

/* Empty state: a white note on the dark band */
.leerzustand {
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: var(--space-xl) var(--space-lg);
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
  color: var(--color-ink);
  text-align: center;

  /* Light surface inside the dark band: outlined controls switch back to blue */
  --color-fg: var(--color-ink);
  --color-line: var(--color-blue);
  --shadow-color: var(--color-blue);
}

.leerzustand h3 {
  margin: var(--space-sm) 0 var(--space-xs);
  font-size: var(--text-lg);
}

.leerzustand p {
  margin: 0;
  font-size: var(--text-sm);
  line-height: var(--leading-body);
}

.filter-zuruecksetzen {
  margin-top: var(--space-md);
}

/* Loading and error state in place of the cards */
.archiv-status {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-sm);
}

/* Note to Termine: white card with the offset shadow; text and button side by side from 48rem */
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

  .hinweis-button {
    flex-shrink: 0;
  }
}

.nach-oben {
  margin-top: var(--space-lg);
}
</style>
