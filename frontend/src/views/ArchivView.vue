<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { ChevronLeft, ChevronRight } from '@lucide/vue'
import type { PublicEvent } from '@/api/events'
import type { PublicImage } from '@/api/catalog'
import { useEventList } from '@/composables/useEventList'
import { formatEventWhen, parseLocalDate } from '@/utils/eventDates'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'

/*
 * The archive: past events from the API (most recent first), one card per event with its main
 * photo. The lightbox shows all photos of the event. An event lands here by itself once it is over.
 */
const { events: vergangeneTermine, loading, failed, load } = useEventList('past')

const tagUndMonat = new Intl.DateTimeFormat('de-DE', { day: 'numeric', month: 'long' })

/* "5. Dezember", for several days "5. Dezember bis 7. Dezember" */
function datum(event: PublicEvent): string {
  const start = tagUndMonat.format(parseLocalDate(event.startDate))
  if (event.endDate === null || event.endDate === event.startDate) return start
  return `${start} bis ${tagUndMonat.format(parseLocalDate(event.endDate))}`
}

const jahr = (event: PublicEvent) => parseLocalDate(event.startDate).getFullYear()

/* The main photo, else the first one */
const titelbild = (event: PublicEvent): PublicImage | null =>
  event.images.find((image) => image.isPrimary) ?? event.images[0] ?? null

/* Main photo first, the others in the team's order */
function fotosVon(event: PublicEvent): PublicImage[] {
  const main = titelbild(event)
  return main ? [main, ...event.images.filter((image) => image !== main)] : []
}

const altText = (image: PublicImage, event: PublicEvent, index: number) =>
  image.description ?? `Foto ${index + 1} von ${event.name}`

const suche = ref('')
const ausgewaehltesJahr = ref('Alle')
const ausgewaehlterTermin = ref<PublicEvent | null>(null)
const fotoIndex = ref(0)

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

const lightboxFotos = computed(() => (ausgewaehlterTermin.value ? fotosVon(ausgewaehlterTermin.value) : []))
const aktuellesFoto = computed(() => lightboxFotos.value[fotoIndex.value] ?? null)

function lightboxOeffnen(event: PublicEvent) {
  fotoIndex.value = 0
  ausgewaehlterTermin.value = event
}

function lightboxSchliessen() {
  ausgewaehlterTermin.value = null
}

/* Next or previous photo, wrapping around like the sliders */
function blaettern(schritt: -1 | 1) {
  const anzahl = lightboxFotos.value.length
  if (anzahl > 1) {
    fotoIndex.value = (fotoIndex.value + schritt + anzahl) % anzahl
  }
}

function tasteBehandeln(event: KeyboardEvent) {
  if (!ausgewaehlterTermin.value) return
  if (event.key === 'Escape') lightboxSchliessen()
  if (event.key === 'ArrowLeft') blaettern(-1)
  if (event.key === 'ArrowRight') blaettern(1)
}

watch(ausgewaehlterTermin, (termin) => {
  document.body.style.overflow = termin ? 'hidden' : ''
})

onMounted(() => {
  window.addEventListener('keydown', tasteBehandeln)
})

onUnmounted(() => {
  window.removeEventListener('keydown', tasteBehandeln)
  document.body.style.overflow = ''
})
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
              <svg viewBox="0 0 24 24" aria-hidden="true">
                <circle cx="11" cy="11" r="7"></circle>
                <path d="m16 16 4 4"></path>
              </svg>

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
          <button
            v-for="(event, index) in gefilterteTermine"
            :key="event.id"
            class="galerie-karte"
            :class="{ 'karte-hervorgehoben': index === 0 }"
            type="button"
            :aria-label="event.images.length > 0 ? `Fotos von ${event.name} ansehen` : `${event.name} ansehen`"
            @click="lightboxOeffnen(event)"
          >
            <div class="bildbereich">
              <img
                v-if="titelbild(event)"
                :src="titelbild(event)!.url"
                :alt="altText(titelbild(event)!, event, 0)"
                loading="lazy"
              />
              <span v-else class="bild-platzhalter">Noch keine Fotos</span>

              <span v-if="index === 0" class="bild-markierung">
                EINBLICK
              </span>

              <span class="bild-oeffnen" aria-hidden="true">
                <svg viewBox="0 0 24 24">
                  <path d="M7 17 17 7M7 7h10v10"></path>
                </svg>
              </span>
            </div>

            <div class="karten-inhalt">
              <div class="karten-meta">
                <span>{{ datum(event) }}</span>
                <span class="meta-punkt"></span>
                <span>{{ jahr(event) }}</span>
              </div>

              <h3>{{ event.name }}</h3>
              <p v-if="event.description">{{ event.description }}</p>

              <span class="mehr-erfahren">
                <template v-if="event.images.length > 1">{{ event.images.length }} Fotos ansehen</template>
                <template v-else-if="event.images.length === 1">Foto ansehen</template>
                <template v-else>Details ansehen</template>
                <svg viewBox="0 0 24 24" aria-hidden="true">
                  <path d="M5 12h14M13 6l6 6-6 6"></path>
                </svg>
              </span>
            </div>
          </button>
        </div>

        <div v-else class="leerzustand">
          <div class="leer-icon">
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <rect x="3" y="3" width="18" height="18" rx="3"></rect>
              <circle cx="8.5" cy="8.5" r="1.5"></circle>
              <path d="m21 15-5-5L5 21"></path>
            </svg>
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
          <svg viewBox="0 0 24 24" aria-hidden="true">
            <path d="M5 12h14M13 6l6 6-6 6"></path>
          </svg>
        </RouterLink>
      </aside>
    </div>

    <Teleport to="body">
      <div
        v-if="ausgewaehlterTermin"
        class="lightbox"
        role="dialog"
        aria-modal="true"
        :aria-label="ausgewaehlterTermin.name"
        @click.self="lightboxSchliessen"
      >
        <button
          class="lightbox-schliessen"
          type="button"
          aria-label="Bildansicht schließen"
          @click="lightboxSchliessen"
        >
          <svg viewBox="0 0 24 24" aria-hidden="true">
            <path d="m18 6-12 12M6 6l12 12"></path>
          </svg>
        </button>

        <div class="lightbox-inhalt">
          <img
            v-if="aktuellesFoto"
            :src="aktuellesFoto.url"
            :alt="altText(aktuellesFoto, ausgewaehlterTermin, fotoIndex)"
          />

          <!-- Several photos: browse with the buttons or the arrow keys, wrapping around -->
          <div v-if="lightboxFotos.length > 1" class="lightbox-navigation">
            <BaseButton variant="secondary" size="sm" @click="blaettern(-1)">
              <BaseIcon :icon="ChevronLeft" label="Vorheriges Foto" />
            </BaseButton>
            <span aria-live="polite">Foto {{ fotoIndex + 1 }} von {{ lightboxFotos.length }}</span>
            <BaseButton variant="secondary" size="sm" @click="blaettern(1)">
              <BaseIcon :icon="ChevronRight" label="Nächstes Foto" />
            </BaseButton>
          </div>

          <div class="lightbox-text">
            <span>{{ formatEventWhen(ausgewaehlterTermin) }} · {{ ausgewaehlterTermin.location }}</span>
            <h2>{{ ausgewaehlterTermin.name }}</h2>
            <p v-if="ausgewaehlterTermin.description">{{ ausgewaehlterTermin.description }}</p>
          </div>
        </div>
      </div>
    </Teleport>
  </main>
</template>

<style scoped>
.archiv-seite {
  min-height: 100vh;
  padding: 3rem 7% 5rem;
  background: #f5f4ef;
  color: #1e222c;
}

.archiv-container {
  width: 100%;
  max-width: 1250px;
  margin: 0 auto;
}

/* Page introduction */

.seitenkopf h1 {
  margin: 1rem 0 0;
  color: #1e222c;
  font-size: clamp(3rem, 5vw, 4.7rem);
  font-weight: 800;
  letter-spacing: -0.075em;
  line-height: 0.98;
}
.seitenkopf h1 span:first-child {
  color: #1e222c;
}

.seitenkopf h1 span:last-child {
  color: #4d648a;
}
.archiv-kopftext {
  max-width: 750px;
}

.bereich-label {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: #777659;
  font-size: 0.7rem;
  font-weight: 800;
  letter-spacing: 0.13em;
}

.label-linie {
  width: 25px;
  height: 2px;
  background: #b98559;
}

.seitenkopf h1 {
  margin: 1rem 0 0;
  color: #1e222c;
  font-size: clamp(3rem, 5vw, 4.7rem);
  font-weight: 800;
  letter-spacing: -0.075em;
  line-height: 0.98;
}

.seitenkopf h1 span {
  color: #4d648a;
}

.kopf-beschreibung {
  max-width: 370px;
  margin: 0 0 0.3rem;
  color: #68717c;
  font-size: 0.95rem;
  line-height: 1.8;
}

/* Gallery and result count */

.archiv-bereich {
  padding-top: 1.5rem;
  border-top: 1px solid #e3e1d9;
}

.bereich-kopf {
  display: flex;
  justify-content: flex-end;
  margin-bottom: 1.3rem;
}

.ergebnis-anzahl {
  padding: 8px 13px;
  border: 1px solid #e3e1d9;
  border-radius: 30px;
  color: #4d648a;
  font-size: 0.85rem;
  font-weight: 700;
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
  color: #1e222c;
  font-size: 0.9rem;
  font-weight: 700;
}

.suchfeld-eingabe {
  display: flex;
  min-height: 54px;
  align-items: center;
  gap: 12px;
  padding: 0 16px;
  border: 1px solid #c9c7bc;
  border-radius: 8px 18px 8px 18px;
  background: #fff;
  transition: border-color 0.2s ease, box-shadow 0.2s ease;
}

.suchfeld-eingabe:focus-within {
  border-color: #4d648a;
  box-shadow: 0 0 0 3px rgb(77 100 138 / 18%);
}

.suchfeld-eingabe svg {
  width: 21px;
  height: 21px;
  flex-shrink: 0;
  fill: none;
  stroke: #777659;
  stroke-width: 1.7;
  stroke-linecap: round;
}

.suchfeld input {
  width: 100%;
  min-width: 0;
  min-height: 50px;
  border: none;
  outline: none;
  background: transparent;
  color: #1e222c;
  font: inherit;
  font-size: 1rem;
}

.suchfeld input::placeholder {
  color: #777;
  opacity: 1;
}

.jahresfilter select {
  width: 100%;
  min-height: 54px;
  padding: 0 16px;
  border: 1px solid #c9c7bc;
  border-radius: 8px 18px 8px 18px;
  outline: none;
  background: #fff;
  color: #1e222c;
  font: inherit;
  font-size: 1rem;
  cursor: pointer;
}

.jahresfilter select:focus-visible {
  border-color: #4d648a;
  box-shadow: 0 0 0 3px rgb(77 100 138 / 18%);
}

/* Gallery cards */

.bilderraster {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 1.5rem;
}

.galerie-karte {
  display: flex;
  min-width: 0;
  flex-direction: column;
  padding: 0;
  overflow: hidden;
  border: 1px solid #e3e1d9;
  border-radius: 25px 8px 25px 8px;
  background: #fff;
  color: inherit;
  text-align: left;
  cursor: pointer;
  transition: transform 0.25s ease, box-shadow 0.25s ease;
}

.galerie-karte:nth-child(even) {
  border-radius: 8px 25px 8px 25px;
}

.galerie-karte:hover {
  transform: translateY(-5px);
  box-shadow: 0 14px 30px rgb(30 34 44 / 9%);
}

.karte-hervorgehoben {
  grid-column: 1 / -1;
  display: grid;
  grid-template-columns: 1.35fr 0.85fr;
  align-items: center;
  gap: 2rem;
  padding: 1rem;
}

.karte-hervorgehoben .bildbereich {
  border-radius: 18px 6px 18px 6px;
}

.bildbereich {
  position: relative;
  width: 100%;
  aspect-ratio: 1.55 / 1;
  overflow: hidden;
  background: #dce3ec;
}

/* Event without photos yet: a calm area with a short note instead of an empty frame */
.bild-platzhalter {
  display: grid;
  width: 100%;
  height: 100%;
  place-items: center;
  background: var(--color-cream);
  font-size: var(--text-sm);
}

.bildbereich img {
  display: block;
  width: 100%;
  height: 100%;
  object-fit: cover;
  transition: transform 0.55s ease;
}

.galerie-karte:hover .bildbereich img,
.galerie-karte:focus-visible .bildbereich img {
  transform: scale(1.045);
}

.bild-markierung {
  position: absolute;
  top: 16px;
  left: 16px;
  padding: 8px 12px;
  border-radius: 4px;
  background: #1e222c;
  color: #fff;
  font-size: 0.7rem;
  font-weight: 800;
  letter-spacing: 0.12em;
}

.bild-oeffnen {
  position: absolute;
  right: 16px;
  bottom: 16px;
  display: grid;
  width: 42px;
  height: 42px;
  place-items: center;
  border-radius: 50%;
  background: #fff;
  color: #1e222c;
  opacity: 0;
  transform: translateY(6px);
  transition: opacity 0.2s ease, transform 0.2s ease;
}

.bild-oeffnen svg,
.mehr-erfahren svg,
.hinweis-link svg {
  width: 18px;
  height: 18px;
  fill: none;
  stroke: currentColor;
  stroke-width: 1.7;
  stroke-linecap: round;
  stroke-linejoin: round;
}

.galerie-karte:hover .bild-oeffnen,
.galerie-karte:focus-visible .bild-oeffnen {
  opacity: 1;
  transform: translateY(0);
}

.karten-inhalt {
  padding: 1.3rem 1.4rem 1.5rem;
}

.karte-hervorgehoben .karten-inhalt {
  padding: 1.2rem;
}

.karten-meta {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 10px;
  color: #68717c;
  font-size: 0.8rem;
  font-weight: 600;
}

.meta-punkt {
  width: 5px;
  height: 5px;
  border-radius: 50%;
  background: #b98559;
}

.karten-inhalt h3 {
  margin: 12px 0 8px;
  color: #1e222c;
  font-size: 1.35rem;
  font-weight: 800;
  letter-spacing: -0.045em;
  line-height: 1.2;
}

.karte-hervorgehoben .karten-inhalt h3 {
  font-size: clamp(1.8rem, 3vw, 2.6rem);
}

.karten-inhalt p {
  max-width: 440px;
  margin: 0;
  color: #68717c;
  font-size: 0.9rem;
  line-height: 1.7;
}

.mehr-erfahren {
  display: inline-flex;
  align-items: center;
  gap: 9px;
  margin-top: 20px;
  color: #4d648a;
  font-size: 0.9rem;
  font-weight: 800;
}

.mehr-erfahren svg,
.hinweis-link svg {
  transition: transform 0.2s ease;
}

.galerie-karte:hover .mehr-erfahren svg {
  transform: translateX(4px);
}

.galerie-karte:focus-visible {
  outline: 3px solid #4d648a;
  outline-offset: 4px;
}

/* Empty state */

.leerzustand {
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: 65px 20px;
  border: 1px dashed #d2d0c5;
  border-radius: 20px 6px 20px 6px;
  background: #fff;
  text-align: center;
}

.leer-icon {
  display: grid;
  width: 52px;
  height: 52px;
  place-items: center;
  border-radius: 45% 55% 50% 50%;
  background: #dce3ec;
  color: #4d648a;
}

.leer-icon svg {
  width: 23px;
  height: 23px;
  fill: none;
  stroke: currentColor;
  stroke-width: 1.5;
  stroke-linecap: round;
  stroke-linejoin: round;
}

.leerzustand h3 {
  margin: 20px 0 8px;
  font-size: 1.5rem;
  font-weight: 800;
  letter-spacing: -0.04em;
}

.leerzustand p {
  margin: 0;
  color: #68717c;
  font-size: 0.95rem;
  line-height: 1.6;
}

.filter-zuruecksetzen {
  min-height: 48px;
  margin-top: 22px;
  padding: 10px 18px;
  border: 1px solid #4d648a;
  border-radius: 8px 18px 8px 18px;
  background: transparent;
  color: #4d648a;
  font: inherit;
  font-size: 0.9rem;
  font-weight: 700;
  cursor: pointer;
}

.filter-zuruecksetzen:hover {
  background: #4d648a;
  color: #fff;
}

.filter-zuruecksetzen:focus-visible,
.hinweis-link:focus-visible,
.lightbox-schliessen:focus-visible {
  outline: 3px solid #4d648a;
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
  border: 1px solid #e3e1d9;
  border-radius: 25px 8px 25px 8px;
  background: #eeede6;
}

.hinweis-text {
  flex: 1;
}

.hinweis-text h2 {
  margin: 0.7rem 0 0.5rem;
  color: #1e222c;
  font-size: clamp(1.5rem, 2.5vw, 2rem);
  font-weight: 800;
  letter-spacing: -0.055em;
}

.hinweis-text p {
  max-width: 500px;
  margin: 0;
  color: #68717c;
  font-size: 0.9rem;
  line-height: 1.7;
}

.hinweis-link {
  display: inline-flex;
  min-height: 50px;
  align-items: center;
  justify-content: center;
  gap: 12px;
  flex-shrink: 0;
  padding: 13px 20px;
  border: 1px solid #4d648a;
  border-radius: 8px 18px 8px 18px;
  background: #4d648a;
  color: #fff;
  font-size: 0.9rem;
  font-weight: 800;
  text-decoration: none;
  transition: background 0.2s ease, transform 0.2s ease;
}

.hinweis-link:hover {
  background: #3d5275;
  transform: translateY(-2px);
}

.hinweis-link:hover svg {
  transform: translateX(4px);
}

/* Lightbox */

.lightbox {
  position: fixed;
  z-index: 1000;
  inset: 0;
  display: grid;
  place-items: center;
  padding: 40px 24px;
  background: rgb(20 24 29 / 92%);
  backdrop-filter: blur(7px);
}

.lightbox-inhalt {
  width: min(100%, 950px);
  max-height: 90vh;
  overflow: auto;
  border-radius: 20px 6px 20px 6px;
  background: #f5f4ef;
}

.lightbox-inhalt img {
  display: block;
  width: 100%;
  max-height: 68vh;
  object-fit: contain;
  background: #1e222c;
}

.lightbox-text {
  padding: 22px 28px 26px;
}

.lightbox-navigation {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: var(--space-sm);
  padding: var(--space-sm) var(--space-md) 0;
  font-size: var(--text-sm);
}

/* Loading and error state in place of the cards */
.archiv-status {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-sm);
}

.lightbox-text span {
  color: #4d648a;
  font-size: 0.85rem;
  font-weight: 700;
}

.lightbox-text h2 {
  margin: 8px 0;
  color: #1e222c;
  font-size: 2rem;
  font-weight: 800;
  letter-spacing: -0.05em;
}

.lightbox-text p {
  margin: 0;
  color: #68717c;
  font-size: 0.95rem;
  line-height: 1.6;
}

.lightbox-schliessen {
  position: absolute;
  top: 24px;
  right: 28px;
  display: grid;
  width: 48px;
  height: 48px;
  place-items: center;
  border: 1px solid rgb(255 255 255 / 55%);
  border-radius: 50%;
  background: transparent;
  color: #fff;
  cursor: pointer;
}

.lightbox-schliessen svg {
  width: 22px;
  height: 22px;
  fill: none;
  stroke: currentColor;
  stroke-width: 1.6;
  stroke-linecap: round;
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

  .karte-hervorgehoben {
    grid-template-columns: 1fr;
    gap: 0;
  }

  .karte-hervorgehoben .karten-inhalt {
    padding: 1.3rem 1rem 1rem;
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

  .seitenkopf h1 {
    font-size: clamp(2.8rem, 11vw, 4rem);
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

  .bilderraster {
    grid-template-columns: 1fr;
    gap: 1.2rem;
  }

  .karte-hervorgehoben {
    grid-column: auto;
  }

  .bildbereich {
    aspect-ratio: 1.35 / 1;
  }

  .karten-inhalt {
    padding: 1.1rem 1.2rem 1.3rem;
  }

  .karte-hervorgehoben .karten-inhalt h3 {
    font-size: 2rem;
  }

  .archiv-hinweis {
    margin-top: 2.5rem;
    padding: 1.5rem 1.2rem;
  }

  .hinweis-link {
    width: 100%;
  }

  .lightbox {
    padding: 70px 14px 20px;
  }

  .lightbox-schliessen {
    top: 14px;
    right: 16px;
  }

  .lightbox-text {
    padding: 18px;
  }

  .lightbox-text h2 {
    font-size: 1.6rem;
  }
}

@media (prefers-reduced-motion: reduce) {
  .archiv-seite *,
  .archiv-seite *::before,
  .archiv-seite *::after,
  .lightbox *,
  .lightbox *::before,
  .lightbox *::after {
    scroll-behavior: auto !important;
    transition-duration: 0.01ms !important;
    animation-duration: 0.01ms !important;
    animation-iteration-count: 1 !important;
  }
}
</style>
