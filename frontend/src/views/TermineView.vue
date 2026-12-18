
<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { events } from '../data/events'

const { t, locale } = useI18n({ useScope: 'global' })

function datumUmwandeln(datum: string): Date {
  const [tag, monat, jahr] = datum.split('.').map(Number)

  if (
    !tag || !monat || !jahr ||
    !Number.isFinite(tag) ||
    !Number.isFinite(monat) ||
    !Number.isFinite(jahr)
  ) {
    return new Date(NaN)
  }

  return new Date(jahr, monat - 1, tag)
}

function heutigesDatumErstellen(): Date {
  const heute = new Date()

  return new Date(
    heute.getFullYear(),
    heute.getMonth(),
    heute.getDate(),
  )
}

const kommendeTermine = computed(() => {
  const heute = heutigesDatumErstellen()

  return events
    .filter((event) => {
      const datum = datumUmwandeln(event.startDate)
      return !Number.isNaN(datum.getTime()) && datum >= heute
    })
    .sort((a, b) => {
      return (
        datumUmwandeln(a.startDate).getTime() -
        datumUmwandeln(b.startDate).getTime()
      )
    })
})

function datumFormatieren(datum: string) {
  const localeCode = locale.value === 'en' ? 'en-GB' : 'de-DE'

  return datumUmwandeln(datum).toLocaleDateString(localeCode, {
    month: 'long',
  })
}

function datumJahr(datum: string) {
  return datumUmwandeln(datum).getFullYear()
}
</script>

<template>
  <main id="top" class="termine-seite">

    <!-- Heller Kopfbereich -->
    <header class="termine-intro">
      <div class="intro-container">
        <span class="intro-label">
          <span class="intro-line"></span>
          {{ t('datesPage.introLabel') }}
        </span>

        <h1>
          <span>{{ t('datesPage.titleFirst') }}</span>
          <span>{{ t('datesPage.titleSecond') }}</span>
        </h1>

        <p class="intro-description">
          {{ t('datesPage.introDescription') }}
        </p>
      </div>
    </header>

    <!-- Dunkler Terminbereich -->
    <section class="termine-bereich" aria-labelledby="termine-titel">
      <div class="bereich-container">

        <div class="bereich-kopf">
          <div class="bereich-titel">
            <div class="bereich-nummer">01</div>

            <div>
              <span class="bereich-kicker">
                {{ t('datesPage.sectionKicker') }}
              </span>
              <h2 id="termine-titel">
                {{ t('datesPage.sectionTitle') }}
              </h2>
            </div>
          </div>

          <span class="termine-anzahl" aria-live="polite">
            {{ kommendeTermine.length }}
            {{ kommendeTermine.length === 1
              ? t('datesPage.appointment')
              : t('datesPage.appointments') }}
          </span>
        </div>

        <!-- Vorhandene Termine -->
        <div v-if="kommendeTermine.length > 0" class="termine-liste">
          <article
            v-for="(event, index) in kommendeTermine"
            :key="event.startDate + event.name"
            class="termin-karte"
          >
            <div class="termin-kartenkopf">
              <span class="termin-index">
                {{ t('datesPage.eventLabel') }}
                {{ String(index + 1).padStart(2, '0') }}
              </span>

              <span class="termin-symbol" aria-hidden="true">✳</span>
            </div>

            <div class="termin-inhalt">

              <!-- Datum -->
              <div class="termin-datum">
                <span class="datum-tag">
                  {{ event.startDate.split('.')[0] }}
                </span>

                <span class="datum-monat">
                  {{ datumFormatieren(event.startDate) }}
                </span>

                <span class="datum-jahr">
                  {{ datumJahr(event.startDate) }}
                </span>
              </div>

              <!-- Informationen -->
              <div class="termin-details">
                <h3>{{ event.name }}</h3>

                <div class="termin-meta">
                  <span v-if="event.startTime" class="meta-element">
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                      <circle cx="12" cy="12" r="9" />
                      <path d="M12 7v5l3 2" />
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
                      <path d="M20 10c0 5-8 12-8 12S4 15 4 10a8 8 0 1 1 16 0Z" />
                      <circle cx="12" cy="10" r="2.5" />
                    </svg>

                    <span>{{ event.location }}</span>
                  </span>
                </div>

                <p
                  v-if="event.description"
                  class="termin-beschreibung"
                >
                  {{ event.description }}
                </p>
              </div>
            </div>

            <div class="termin-kartenfuss">
              <span>PRINT&amp;BITE · BBS I</span>
              <span class="kartenpfeil" aria-hidden="true">↗</span>
            </div>
          </article>
        </div>

        <!-- Keine Termine -->
        <div v-else class="keine-termine">
          <div class="leer-icon">
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <rect x="3" y="5" width="18" height="16" rx="2" />
              <path d="M16 3v4M8 3v4M3 10h18" />
              <path d="m9 15 2 2 4-4" />
            </svg>
          </div>

          <span class="leer-kicker">
            {{ t('datesPage.noEventsLabel') }}
          </span>

          <h3>{{ t('datesPage.noEventsTitle') }}</h3>

          <p>
            {{ t('datesPage.noEventsDescription') }}
          </p>
        </div>

      </div>
    </section>

    <!-- Archiv-Hinweis -->
    <section class="archiv-bereich">
      <div class="archiv-hinweis">
        <div class="archiv-copy">
          <span class="archiv-label">
            {{ t('datesPage.archiveLabel') }}
          </span>

          <h2>
            {{ t('datesPage.archiveTitle') }}<br />
            {{ t('datesPage.archiveTitleSecond') }}
          </h2>

          <p>
            {{ t('datesPage.archiveDescription') }}
          </p>
        </div>

        <RouterLink to="/archiv" class="archiv-link">
          {{ t('datesPage.archiveLink') }}
          <span aria-hidden="true">↗</span>
        </RouterLink>

        <span class="archiv-deko" aria-hidden="true">✳</span>
      </div>
    </section>

    <!-- Zurück nach oben -->
    <div class="back-to-top">
      <a href="#top">
        {{ t('datesPage.backToTop') }}
        <span>↑</span>
      </a>
    </div>

  </main>
</template>


<style scoped>
/* Farbvariablen und Grundeinstellungen */

.termine-seite {
  --pb-dark: #1e222c;
  --pb-blue: #4d648a;
  --pb-olive: #777659;
  --pb-gray: #8b949b;
  --pb-accent: #d9a477;
  --pb-paper: #f5f4ef;
  --pb-white: #f8f7f3;

  width: 100%;
  overflow-x: clip;
  background: var(--pb-paper);
  color: var(--pb-dark);
  font-family: Arial, Helvetica, sans-serif;
  box-sizing: border-box;
}

.termine-seite *,
.termine-seite *::before,
.termine-seite *::after {
  box-sizing: border-box;
}

.termine-seite button,
.termine-seite a {
  font: inherit;
}

.termine-seite a:focus-visible {
  outline: 3px solid var(--pb-accent);
  outline-offset: 5px;
}

/* Heller Kopfbereich – wie auf der Archivseite */

.termine-intro {
  padding: 3.5rem 7% 3rem;
  background: var(--pb-paper);
}

.intro-container {
  width: 100%;
  max-width: 1250px;
  margin: 0 auto;
}

.intro-label {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: var(--pb-olive);
  font-size: 0.7rem;
  font-weight: 800;
  letter-spacing: 0.13em;
}

.intro-line {
  width: 25px;
  height: 2px;
  background: var(--pb-accent);
}

.intro-container h1 {
  display: flex;
  flex-wrap: wrap;
  gap: 0.2em;
  margin: 1.2rem 0 1rem;
  font-size: clamp(3rem, 5vw, 4.7rem);
  font-weight: 800;
  letter-spacing: -0.075em;
  line-height: 0.98;
}

.intro-container h1 span:first-child {
  color: var(--pb-dark);
}

.intro-container h1 span:last-child {
  color: var(--pb-blue);
}

.intro-description {
  max-width: 520px;
  margin: 1.5rem 0 0;
  color: #656b73;
  font-size: 1rem;
  line-height: 1.7;
}

/* Dunkler Terminbereich */

.termine-bereich {
  padding: 3rem 7% 4rem;
  background: var(--pb-dark);
  color: white;
}

.bereich-container {
  width: 100%;
  max-width: 1250px;
  margin: 0 auto;
}

.bereich-kopf {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 2rem;
  margin-bottom: 2.5rem;
  padding-bottom: 1.4rem;
  border-bottom: 1px solid rgb(255 255 255 / 18%);
}

.bereich-titel {
  display: flex;
  align-items: center;
  gap: 1.1rem;
}

.bereich-nummer {
  display: grid;
  width: 48px;
  height: 48px;
  flex-shrink: 0;
  place-items: center;
  border-radius: 50%;
  background: var(--pb-accent);
  color: var(--pb-dark);
  font-size: 0.9rem;
  font-weight: 900;
}

.bereich-kicker {
  display: block;
  margin-bottom: 0.2rem;
  color: var(--pb-accent);
  font-size: 0.68rem;
  font-weight: 900;
  letter-spacing: 0.13em;
}

.bereich-kopf h2 {
  margin: 0;
  color: white;
  font-size: clamp(2rem, 4vw, 3.2rem);
  font-weight: 800;
  letter-spacing: -0.065em;
  line-height: 1;
}

.termine-anzahl {
  flex-shrink: 0;
  padding: 0.65rem 1.1rem;
  border: 1px solid rgb(255 255 255 / 25%);
  border-radius: 30px;
  color: var(--pb-accent);
  font-size: 0.85rem;
  font-weight: 800;
}

/* Terminkarten als Liste */

.termine-liste {
  display: flex;
  flex-direction: column;
  gap: 1.2rem;
}

.termin-karte {
  min-width: 0;
  padding: 1.3rem 1.4rem 1.1rem;
  border: 1px solid rgb(30 34 44 / 8%);
  border-radius: 25px 8px 25px 8px;
  background: var(--pb-white);
  color: var(--pb-dark);
  box-shadow: 0 4px 14px rgb(0 0 0 / 12%);
  transition: transform 0.25s ease, box-shadow 0.25s ease;
}

.termin-karte:nth-child(even) {
  border-radius: 8px 25px 8px 25px;
}

.termin-karte:hover {
  transform: translateY(-4px);
  box-shadow: 0 14px 30px rgb(0 0 0 / 22%);
}

.termin-kartenkopf {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding-bottom: 0.9rem;
  border-bottom: 1px solid #e6e4dd;
}

.termin-index {
  color: var(--pb-gray);
  font-size: 0.65rem;
  font-weight: 900;
  letter-spacing: 0.12em;
}

.termin-symbol {
  color: var(--pb-accent);
  font-size: 1.4rem;
}

/* Datum und Inhalt */

.termin-inhalt {
  display: grid;
  grid-template-columns: 105px minmax(0, 1fr);
  align-items: start;
  gap: 1.3rem;
  padding: 1.5rem 0;
}

.termin-datum {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  min-height: 105px;
  padding: 0.8rem 0.5rem;
  border-radius: 15px 15px 15px 4px;
  background: #e8e5dc;
  color: var(--pb-dark);
  transform: rotate(-2deg);
}

.datum-tag {
  font-size: 2.8rem;
  font-weight: 900;
  letter-spacing: -0.09em;
  line-height: 1;
}

.datum-monat {
  margin-top: 0.25rem;
  color: var(--pb-olive);
  font-size: 0.72rem;
  font-weight: 900;
  letter-spacing: 0.08em;
  text-transform: uppercase;
}

.datum-jahr {
  margin-top: 0.2rem;
  color: #737782;
  font-size: 0.65rem;
  font-weight: 700;
}

.termin-details {
  min-width: 0;
}

.termin-details h3 {
  margin: 0 0 0.8rem;
  color: var(--pb-dark);
  font-size: clamp(1.2rem, 2vw, 1.55rem);
  font-weight: 900;
  letter-spacing: -0.045em;
  line-height: 1.2;
  overflow-wrap: anywhere;
  transition: color 0.2s ease;
}

.termin-karte:hover .termin-details h3 {
  color: var(--pb-blue);
}

.termin-meta {
  display: flex;
  flex-direction: column;
  gap: 0.65rem;
  color: #68717c;
  font-size: 0.85rem;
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
  stroke: var(--pb-olive);
  stroke-width: 1.7;
  stroke-linecap: round;
  stroke-linejoin: round;
}

.termin-beschreibung {
  margin: 0.9rem 0 0;
  color: #68717c;
  font-size: 0.86rem;
  line-height: 1.7;
}

/* Kartenabschluss */

.termin-kartenfuss {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding-top: 0.9rem;
  border-top: 1px solid #e6e4dd;
  color: var(--pb-gray);
  font-size: 0.62rem;
  font-weight: 800;
  letter-spacing: 0.1em;
}

.kartenpfeil {
  color: var(--pb-blue);
  font-size: 1.2rem;
}

/* Leerer Zustand */

.keine-termine {
  padding: 3.5rem 2rem;
  border: 1px solid rgb(255 255 255 / 10%);
  border-radius: 25px 8px 25px 8px;
  background: #292e3a;
  text-align: center;
}

.leer-icon {
  display: grid;
  width: 60px;
  height: 60px;
  place-items: center;
  margin: 0 auto 1.2rem;
  border-radius: 18px 5px 18px 5px;
  background: var(--pb-accent);
  color: var(--pb-dark);
}

.leer-icon svg {
  width: 27px;
  height: 27px;
  fill: none;
  stroke: currentColor;
  stroke-width: 1.7;
  stroke-linecap: round;
  stroke-linejoin: round;
}

.leer-kicker {
  color: var(--pb-accent);
  font-size: 0.68rem;
  font-weight: 900;
  letter-spacing: 0.13em;
}

.keine-termine h3 {
  margin: 0.7rem 0;
  color: white;
  font-size: clamp(1.5rem, 3vw, 2rem);
  font-weight: 900;
  letter-spacing: -0.05em;
}

.keine-termine p {
  max-width: 440px;
  margin: 0 auto;
  color: #c1c4cb;
  font-size: 0.9rem;
  line-height: 1.7;
}

/* Archiv-Hinweis */

.archiv-bereich {
  padding: 3rem 7%;
  background: #f5f4ef;
}

.archiv-hinweis {
  position: relative;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 2rem;
  max-width: 1250px;
  margin: 0 auto;
  padding: 2.2rem 2.5rem;
  border-radius: 25px 8px 25px 8px;
  background: #e8e5dc;
  box-shadow: 7px 7px 0 var(--pb-accent);
}

.archiv-copy {
  position: relative;
  z-index: 1;
  max-width: 650px;
}

.archiv-label {
  display: inline-block;
  margin-bottom: 0.7rem;
  color: var(--pb-olive);
  font-size: 0.7rem;
  font-weight: 800;
  letter-spacing: 0.14em;
  text-transform: uppercase;
}

.archiv-copy h2 {
  margin: 0 0 0.7rem;
  color: var(--pb-dark);
  font-size: clamp(1.6rem, 3vw, 2.2rem);
  font-weight: 800;
  letter-spacing: -0.05em;
  line-height: 1.15;
}

.archiv-copy p {
  max-width: 600px;
  margin: 0;
  color: #555e69;
  font-size: 1rem;
  line-height: 1.8;
}

.archiv-link {
  position: relative;
  z-index: 1;
  display: inline-flex;
  flex-shrink: 0;
  align-items: center;
  justify-content: center;
  gap: 1rem;
  padding: 1rem 1.4rem;
  border: none;
  border-radius: 5px 15px 5px 15px;
  background: var(--pb-dark);
  color: #fff;
  font-size: 0.9rem;
  font-weight: 700;
  text-decoration: none;
  transition: background 0.2s ease, transform 0.2s ease;
}

.archiv-link:hover {
  background: var(--pb-blue);
  transform: translateY(-3px);
}

.archiv-link span {
  font-size: 1.2rem;
  transition: transform 0.2s ease;
}

.archiv-link:hover span {
  transform: translate(3px, -3px);
}

.archiv-deko {
  display: none;
}
/* Zur�ck nach oben */

.back-to-top {
  display: flex;
  justify-content: flex-end;
  padding: 1.8rem 7%;
  background: var(--pb-paper);
}

.back-to-top a {
  padding-bottom: 0.4rem;
  border-bottom: 2px solid var(--pb-accent);
  color: var(--pb-blue);
  font-weight: 800;
  text-decoration: none;
  transition: color 180ms ease;
}

.back-to-top a:hover {
  color: var(--pb-olive);
}

.back-to-top a span {
  display: inline-block;
  margin-left: 0.3rem;
  transition: transform 180ms ease;
}

.back-to-top a:hover span {
  transform: translateY(-3px);
}

/* Tablet */

@media (max-width: 900px) {
  .archiv-hinweis {
    align-items: flex-start;
    flex-direction: column;
  }
}

/* Smartphone */

@media (max-width: 700px) {
  .termine-intro {
    padding: 2.5rem 7% 2rem;
  }

  .intro-container h1 {
    font-size: clamp(2.8rem, 11vw, 4rem);
  }

  .intro-description {
    font-size: 0.95rem;
  }

  .termine-bereich {
    padding: 2.8rem 7% 3.5rem;
  }

  .bereich-kopf {
    align-items: flex-start;
    flex-direction: column;
    gap: 1.2rem;
    margin-bottom: 2rem;
  }

  .bereich-titel {
    gap: 0.8rem;
  }

  .bereich-nummer {
    width: 40px;
    height: 40px;
    font-size: 0.8rem;
  }

  .bereich-kopf h2 {
    font-size: 2.3rem;
  }

  .termin-karte {
    padding: 1.1rem 1rem;
  }

  .termin-inhalt {
    grid-template-columns: 85px minmax(0, 1fr);
    gap: 1rem;
  }

  .termin-datum {
    min-height: 90px;
  }

  .datum-tag {
    font-size: 2.4rem;
  }

  .termin-details h3 {
    font-size: 1.2rem;
  }

.archiv-bereich {
  padding: 2.5rem 7%;
}

.archiv-hinweis {
  gap: 1.5rem;
  padding: 1.7rem;
}

.archiv-copy p {
  font-size: 0.95rem;
}

  .back-to-top {
    padding: 1.8rem 7%;
  }
}

@media (max-width: 380px) {
  .termin-inhalt {
    grid-template-columns: 1fr;
  }

  .termin-datum {
    flex-direction: row;
    justify-content: flex-start;
    gap: 0.5rem;
    width: fit-content;
    min-height: auto;
    padding: 0.6rem 0.8rem;
  }

  .datum-tag {
    font-size: 2rem;
  }

  .datum-monat {
    margin-top: 0;
  }

  .datum-jahr {
    margin-top: 0;
  }
}

/* Barrierefreiheit */

@media (prefers-reduced-motion: reduce) {
  .termine-seite *,
  .termine-seite *::before,
  .termine-seite *::after {
    scroll-behavior: auto !important;
    transition-duration: 0.01ms !important;
    animation-duration: 0.01ms !important;
    animation-iteration-count: 1 !important;
  }
}

@media (forced-colors: active) {
  .archiv-link:focus-visible,
  .back-to-top a:focus-visible {
    outline: 3px solid Highlight;
  }
}
</style>
