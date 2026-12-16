<script setup lang="ts">
import type { PublicEvent } from '@/api/events'
import { useEventList } from '@/composables/useEventList'
import { formatEventWhen, parseLocalDate } from '@/utils/eventDates'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'

/* Upcoming events from the API: not over yet (running ones included), soonest first */
const { events: kommendeTermine, loading, failed, load } = useEventList('upcoming')

const monatKurz = new Intl.DateTimeFormat('de-DE', { month: 'short' })

/* "DEZ" for the date block */
function monat(event: PublicEvent): string {
  return monatKurz.format(parseLocalDate(event.startDate)).replace('.', '').toUpperCase()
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
            <span class="bereich-label">AUF EINEN BLICK</span>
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

              <span class="termin-markierung" aria-hidden="true">✳</span>
            </div>

            <div class="termin-inhalt">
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
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                      <circle cx="12" cy="12" r="9"></circle>
                      <path d="M12 7v5l3 2"></path>
                    </svg>

                    <span>{{ formatEventWhen(event) }}</span>
                  </span>

                  <span v-else-if="event.startTime" class="meta-element">
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                      <circle cx="12" cy="12" r="9"></circle>
                      <path d="M12 7v5l3 2"></path>
                    </svg>

                    <span>
                      {{ event.startTime }}
                      <template v-if="event.endTime">
                        – {{ event.endTime }}
                      </template>
                      Uhr
                    </span>
                  </span>

                  <span class="meta-element">
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                      <path d="M20 10c0 5-8 12-8 12S4 15 4 10a8 8 0 1 1 16 0Z"></path>
                      <circle cx="12" cy="10" r="2.5"></circle>
                    </svg>

                    <span>{{ event.location }}</span>
                  </span>
                </div>

                <p v-if="event.description" class="termin-beschreibung">
                  {{ event.description }}
                </p>
              </div>
            </div>

            <div class="termin-kartenfuss">
              <span>PRINT&amp;BITE · BBS I</span>
              <span aria-hidden="true">↗</span>
            </div>
          </article>
        </div>

        <div v-else class="keine-termine">
          <div class="leer-icon">
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <rect x="3" y="5" width="18" height="16" rx="2"></rect>
              <path d="M16 3v4M8 3v4M3 10h18"></path>
              <path d="m9 15 2 2 4-4"></path>
            </svg>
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
          <span aria-hidden="true">↗</span>
        </RouterLink>
      </aside>
    </div>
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
  background: #f5f4ef;
  color: #1e222c;
}

.termine-container {
  width: 100%;
  max-width: 1250px;
  margin: 0 auto;
}

/* Page introduction */

.seitenkopf {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 3rem;
  margin-bottom: 3rem;
}

.kopf-text {
  max-width: 650px;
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
  font-size: clamp(3.2rem, 5vw, 5rem);
  font-weight: 800;
  letter-spacing: -0.075em;
  line-height: 0.98;
}

.seitenkopf h1 span {
  display: inline;
  color: #4d648a;
}

.beschreibung {
  max-width: 490px;
  margin: 0 0 0.3rem;
  color: #68717c;
  font-size: 0.9rem;
  line-height: 1.8;
}

/* Section heading */

.termine-bereich {
  padding-top: 1.5rem;
  border-top: 1px solid #e3e1d9;
}

.bereich-kopf {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 2rem;
  margin-bottom: 2rem;
}

.bereich-kopf h2 {
  margin: 0.7rem 0 0;
  color: #1e222c;
  font-size: clamp(2rem, 3.5vw, 3rem);
  font-weight: 800;
  letter-spacing: -0.065em;
  line-height: 1.05;
}

.termine-anzahl {
  flex-shrink: 0;
  padding: 9px 15px;
  border: 1px solid #e3e1d9;
  border-radius: 30px;
  background: #fff;
  color: #4d648a;
  font-size: 0.85rem;
  font-weight: 700;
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
  border: 1px solid #e0dfd7;
  border-radius: 20px 20px 20px 5px;
  background: #fff;
  transition: transform 0.25s ease, box-shadow 0.25s ease;
}

.termin-eintrag:nth-child(even) {
  border-radius: 20px 5px 20px 20px;
}

.termin-eintrag:hover {
  transform: translateY(-4px);
  box-shadow: 0 12px 25px rgb(30 34 44 / 9%);
}

/* Card header */

.termin-kartenkopf {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding-bottom: 0.8rem;
  border-bottom: 1px solid #e9e8e2;
}

.termin-index {
  color: #8b949b;
  font-size: 0.65rem;
  font-weight: 700;
  letter-spacing: 0.12em;
}

.termin-markierung {
  color: #d9a477;
  font-size: 1.25rem;
}

/* Event content */

.termin-inhalt {
  display: grid;
  grid-template-columns: 150px minmax(0, 1fr);
  gap: 2rem;
  align-items: center;
  padding: 1.3rem 0;
}

.termin-datum {
  display: flex;
  align-items: center;
  gap: 0.65rem;
  justify-self: start;
  padding: 0.65rem 0.85rem;
  border-radius: 12px 12px 12px 3px;
  background: #e8e5dc;
  color: #4d648a;
  transform: rotate(-2deg);
}

.datum-tag {
  font-size: 2.8rem;
  font-weight: 800;
  letter-spacing: -0.08em;
  line-height: 1;
}

.datum-monat {
  color: #777659;
  font-size: 0.75rem;
  font-weight: 800;
  letter-spacing: 0.1em;
}

.datum-jahr {
  display: none;
}

.termin-details {
  min-width: 0;
}

.termin-details h3 {
  margin: 0 0 0.8rem;
  color: #1e222c;
  font-size: clamp(1.35rem, 2.2vw, 1.8rem);
  font-weight: 800;
  letter-spacing: -0.045em;
  line-height: 1.2;
  overflow-wrap: anywhere;
  transition: color 0.2s ease;
}

.termin-eintrag:hover .termin-details h3 {
  color: #4d648a;
}

/* Event details */

.termin-meta {
  display: flex;
  flex-wrap: wrap;
  gap: 0.8rem 1.8rem;
  color: #68717c;
  font-size: 0.9rem;
  line-height: 1.5;
}

.meta-element {
  display: inline-flex;
  align-items: flex-start;
  gap: 0.6rem;
  min-width: 0;
}

.meta-element svg {
  width: 18px;
  height: 18px;
  flex-shrink: 0;
  margin-top: 1px;
  fill: none;
  stroke: #777659;
  stroke-width: 1.7;
  stroke-linecap: round;
  stroke-linejoin: round;
}

.termin-beschreibung {
  max-width: 700px;
  margin: 0.8rem 0 0;
  color: #68717c;
  font-size: 0.9rem;
  line-height: 1.75;
}

/* Card footer */

.termin-kartenfuss {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  padding-top: 0.8rem;
  border-top: 1px solid #e9e8e2;
  color: #8b949b;
  font-size: 0.62rem;
  font-weight: 700;
  letter-spacing: 0.1em;
}

.termin-kartenfuss span:last-child {
  color: #4d648a;
  font-size: 1rem;
}

/* No events */

.keine-termine {
  padding: 3rem 2rem;
  border: 1px solid #e0dfd7;
  border-radius: 20px;
  background: #fff;
  text-align: center;
}

.leer-icon {
  display: grid;
  width: 54px;
  height: 54px;
  place-items: center;
  margin: 0 auto 1rem;
  border-radius: 45% 55% 50% 50%;
  background: #e8eaf0;
  color: #4d648a;
}

.leer-icon svg {
  width: 25px;
  height: 25px;
  fill: none;
  stroke: currentColor;
  stroke-width: 1.6;
  stroke-linecap: round;
  stroke-linejoin: round;
}

.keine-termine h3 {
  margin: 1.2rem 0 0.5rem;
  color: #1e222c;
  font-size: 1.5rem;
  font-weight: 800;
  letter-spacing: -0.04em;
}

.keine-termine p {
  max-width: 420px;
  margin: 0 auto;
  color: #68717c;
  font-size: 0.9rem;
  line-height: 1.7;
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
  border-radius: 35px 12px 35px 12px;
  background: #e8e5dc;
  color: #1e222c;
  box-shadow: 8px 8px 0 #4d648a;
}

.archiv-copy {
  position: relative;
  z-index: 1;
  max-width: 750px;
}

.archiv-label {
  display: block;
  margin-bottom: 0.8rem;
  color: #777659;
  font-size: 0.65rem;
  font-weight: 700;
  letter-spacing: 0.13em;
}

.archiv-copy h2 {
  margin: 0;
  font-size: clamp(1.6rem, 2.5vw, 2rem);
  font-weight: 800;
  letter-spacing: -0.065em;
  line-height: 1.1;
}

.archiv-copy p {
  max-width: 620px;
  margin: 0.8rem 0 0;
  color: #626b78;
  font-size: 0.88rem;
  line-height: 1.8;
}

.archiv-link {
  display: inline-flex;
  align-items: center;
  gap: 1.5rem;
  margin-top: 1.5rem;
  padding-bottom: 0.6rem;
  border-bottom: 1px solid #777659;
  color: #1e222c;
  font-size: 0.85rem;
  font-weight: 700;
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
  border: 2px solid #1e222c;
  border-radius: 8px 18px 8px 18px;
  background: #d9a477;
  color: #1e222c;
  font-size: 0.9rem;
  font-weight: 800;
  text-decoration: none;
  transition: transform 0.2s ease, box-shadow 0.2s ease;
}

.archiv-decoration:hover {
  transform: translateY(-3px);
  box-shadow: 4px 4px 0 #4d648a;
}

.archiv-decoration span {
  font-size: 1.3rem;
  transition: transform 0.2s ease;
}

.archiv-decoration:hover span {
  transform: translate(3px, -3px);
}

.archiv-decoration:focus-visible {
  outline: 3px solid #4d648a;
  outline-offset: 4px;
}

/* Responsive layout */

@media (max-width: 850px) {
  .seitenkopf {
    align-items: flex-start;
    flex-direction: column;
    gap: 1.5rem;
    margin-bottom: 2.5rem;
  }

  .beschreibung {
    max-width: 550px;
  }
}

@media (max-width: 700px) {
  .termine-seite {
    padding: 2.5rem 1.25rem 3.5rem;
  }

  .seitenkopf h1 {
    font-size: clamp(2.8rem, 11vw, 4rem);
  }

  .bereich-kopf {
    align-items: flex-start;
    flex-direction: column;
    gap: 1rem;
  }

  .termin-eintrag {
    padding: 1rem 1rem 1.1rem;
  }

  .termin-inhalt {
    grid-template-columns: 1fr;
    gap: 1.2rem;
    align-items: start;
    padding: 1.2rem 0;
  }

  .termin-datum {
    margin-left: 0.1rem;
  }

  .datum-tag {
    font-size: 2.4rem;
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
    box-shadow: 5px 5px 0 #4d648a;
  }

  .archiv-decoration {
    width: 75px;
    height: 75px;
  }

  .archiv-decoration span {
    font-size: 2.5rem;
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
