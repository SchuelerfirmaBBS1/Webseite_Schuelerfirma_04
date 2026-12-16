<script setup lang="ts">
import type { PublicEvent } from '@/api/events'
import { useEventList } from '@/composables/useEventList'
import { computed, ref } from 'vue'
import { formatEventWhen, parseLocalDate } from '@/utils/eventDates'
import { mainPhoto, photoAlt, photosOf } from '@/utils/eventPhotos'
import { CalendarDays, Clock, MapPin } from '@lucide/vue'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseLightbox from '@/components/base/BaseLightbox.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'

/* Upcoming events from the API: not over yet (running ones included), soonest first */
const { events: kommendeTermine, loading, failed, load } = useEventList('upcoming')

const monatKurz = new Intl.DateTimeFormat('de-DE', { month: 'short' })

/* "DEZ" for the date block */
function monat(event: PublicEvent): string {
  return monatKurz.format(parseLocalDate(event.startDate)).replace('.', '').toUpperCase()
}

/* Photos in big: all photos of the clicked event, main photo first */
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

function fotosZeigen(event: PublicEvent) {
  lightboxTermin.value = event
  lightboxOpen.value = true
}

/* Ends on a later day than it starts */
function mehrtaegig(event: PublicEvent): boolean {
  return event.endDate !== null && event.endDate !== event.startDate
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

          <span v-if="!loading && !failed" class="termine-anzahl" aria-live="polite">
            {{ kommendeTermine.length }}
            {{ kommendeTermine.length === 1 ? 'Termin' : 'Termine' }}
          </span>
        </div>

        <p v-if="loading" class="termine-status" role="status">Termine werden geladen …</p>

        <div v-else-if="failed" class="termine-status">
          <BaseNotice tone="error">Die Termine konnten gerade nicht geladen werden.</BaseNotice>
          <BaseButton variant="secondary" size="sm" @click="load">Erneut versuchen</BaseButton>
        </div>

        <div v-else-if="kommendeTermine.length > 0" class="termine-liste">
          <article
            v-for="(event, index) in kommendeTermine"
            :key="event.id"
            class="termin-eintrag"
          >
            <div class="termin-kartenkopf">
              <span class="termin-index">
                TERMIN {{ String(index + 1).padStart(2, '0') }}
              </span>
            </div>

            <div class="termin-inhalt" :class="{ 'termin-inhalt--foto': mainPhoto(event) }">
              <div class="termin-datum">
                <span class="datum-tag">
                  {{ parseLocalDate(event.startDate).getDate() }}
                </span>

                <span class="datum-monat">
                  {{ monat(event) }}
                </span>

                <span class="datum-jahr">
                  {{ parseLocalDate(event.startDate).getFullYear() }}
                </span>
              </div>

              <div class="termin-details">
                <h3>{{ event.name }}</h3>

                <div class="termin-meta">
                  <!-- Several days: the whole span in one line, each time after its day -->
                  <span v-if="mehrtaegig(event)" class="meta-element">
                    <BaseIcon :icon="Clock" size="sm" />

                    <span>{{ formatEventWhen(event) }}</span>
                  </span>

                  <span v-else-if="event.startTime" class="meta-element">
                    <BaseIcon :icon="Clock" size="sm" />

                    <span>
                      {{ event.startTime }}
                      <template v-if="event.endTime">
                        – {{ event.endTime }}
                      </template>
                      Uhr
                    </span>
                  </span>

                  <span class="meta-element">
                    <BaseIcon :icon="MapPin" size="sm" />

                    <span>{{ event.location }}</span>
                  </span>
                </div>

                <p v-if="event.description" class="termin-beschreibung">
                  {{ event.description }}
                </p>
              </div>

              <!-- Main photo on the right (on phones on top); opens all photos in big -->
              <button
                v-if="mainPhoto(event)"
                type="button"
                class="termin-foto"
                :aria-label="event.images.length > 1 ? `${event.images.length} Fotos von ${event.name} ansehen` : `Foto von ${event.name} ansehen`"
                @click="fotosZeigen(event)"
              >
                <img :src="mainPhoto(event)!.url" :alt="photoAlt(mainPhoto(event)!, event, 0)" loading="lazy" />
              </button>
            </div>

            <div class="termin-kartenfuss">
              <span>PRINT&amp;BITE · BBS I</span>
            </div>
          </article>
        </div>

        <div v-else class="keine-termine">
          <div class="leer-icon">
            <BaseIcon :icon="CalendarDays" size="lg" />
          </div>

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

    <BaseLightbox v-model:open="lightboxOpen" :images="lightboxFotos" :title="lightboxTermin?.name ?? ''" />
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

.termine-anzahl {
  flex-shrink: 0;
  padding: 9px 15px;
  border: 1px solid var(--color-grey);
  border-radius: 30px;
  background: var(--color-white);
  color: var(--color-blue);
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
}

/* Event list */

.termine-liste {
  display: flex;
  flex-direction: column;
  gap: 1.2rem;
}

.termin-eintrag {
  min-width: 0;
  padding: 1.2rem 1.5rem 1.3rem;
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
  transition: transform 0.25s ease, box-shadow 0.25s ease;
}

.termin-eintrag:hover {
  transform: translateY(-4px);
  box-shadow: var(--shadow-offset) var(--shadow-color);
}

/* Card header */

.termin-kartenkopf {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding-bottom: 0.8rem;
  border-bottom: 1px solid var(--color-grey);
}

.termin-index {
  color: var(--color-ink);
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
}


/* Event content */

.termin-inhalt {
  display: grid;
  grid-template-columns: 150px minmax(0, 1fr);
  gap: 2rem;
  align-items: center;
  padding: 1.3rem 0;
}

/* With a photo: date | text | photo (on phones the photo goes on top, see below) */
.termin-inhalt--foto {
  grid-template-columns: 150px minmax(0, 1fr) minmax(0, 16rem);
}

.termin-foto {
  display: block;
  width: 100%;
  padding: 0;
  overflow: hidden;
  border: 0;
  border-radius: var(--radius-md);
  background: var(--color-cream);
  cursor: zoom-in;
}

.termin-foto img {
  display: block;
  width: 100%;
  aspect-ratio: 4 / 3;
  object-fit: cover;
  transition: transform var(--duration-normal) var(--ease-out);
}

@media (hover: hover) {
  .termin-foto:hover img {
    transform: scale(1.03);
  }
}

.termin-foto:focus-visible {
  box-shadow: var(--focus-ring);
}

.termin-datum {
  display: flex;
  align-items: center;
  gap: 0.65rem;
  justify-self: start;
  padding: 0.65rem 0.85rem;
  border-radius: 12px 12px 12px 3px;
  background: var(--color-cream);
  color: var(--color-blue);
  transform: rotate(-2deg);
}

/* Body font like the front page date badges: Georgia's old-style figures sit too low here */
.datum-tag {
  font-size: var(--text-xl);
  font-weight: var(--weight-heading);
  letter-spacing: var(--tracking-heading);
  line-height: 1;
}

.datum-monat {
  color: var(--color-ink);
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
}

.datum-jahr {
  display: none;
}

.termin-details {
  min-width: 0;
}

.termin-details h3 {
  margin: 0 0 0.8rem;
  color: var(--color-ink);
  font-size: var(--text-lg);
  overflow-wrap: anywhere;
  transition: color 0.2s ease;
}

.termin-eintrag:hover .termin-details h3 {
  color: var(--color-blue);
}

/* Event details */

.termin-meta {
  display: flex;
  flex-wrap: wrap;
  gap: 0.8rem 1.8rem;
  color: var(--color-ink);
  font-size: var(--text-sm);
  line-height: var(--leading-body);
}

.meta-element {
  display: inline-flex;
  align-items: flex-start;
  gap: 0.6rem;
  min-width: 0;
}


.termin-beschreibung {
  max-width: 700px;
  margin: 0.8rem 0 0;
  color: var(--color-ink);
  font-size: var(--text-sm);
  line-height: var(--leading-body);
}

/* Card footer */

.termin-kartenfuss {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  padding-top: 0.8rem;
  border-top: 1px solid var(--color-grey);
  color: var(--color-ink);
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
}


/* No events */

.keine-termine {
  padding: 3rem 2rem;
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
  text-align: center;
}

.leer-icon {
  display: grid;
  width: 54px;
  height: 54px;
  place-items: center;
  margin: 0 auto 1rem;
  border-radius: 45% 55% 50% 50%;
  background: var(--color-cream);
  color: var(--color-blue);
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

  .termin-eintrag {
    padding: 1rem 1rem 1.1rem;
  }

  .termin-inhalt,
  .termin-inhalt--foto {
    grid-template-columns: 1fr;
    gap: 1.2rem;
    align-items: start;
    padding: 1.2rem 0;
  }

  .termin-foto {
    order: -1;
  }

  .termin-datum {
    margin-left: 0.1rem;
  }


  .termin-meta {
    flex-direction: column;
    gap: 0.6rem;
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
  .termin-eintrag,
  .termin-details h3,
  .archiv-link {
    transition: none;
  }
}
</style>
