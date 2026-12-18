
<script setup lang="ts">
import { onMounted, onUnmounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'

const { t } = useI18n({ useScope: 'global' })

interface ArchivBild {
  id: number
  titel: string
  datum: string
  jahr: number
  beschreibung: string
  bild: string
  alt: string
}

const archivBilder: ArchivBild[] = [
]

const ausgewaehltesBild = ref<ArchivBild | null>(null)

function lightboxSchliessen() {
  ausgewaehltesBild.value = null
}

function tasteBehandeln(event: KeyboardEvent) {
  if (event.key === 'Escape') {
    lightboxSchliessen()
  }
}

watch(ausgewaehltesBild, (bild) => {
  document.body.style.overflow = bild ? 'hidden' : ''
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
  <main id="top" class="archiv-seite">

    <header class="seitenkopf">
      <div class="archiv-container">
        <span class="bereich-label">
          <span class="label-linie"></span>
          {{ t('archivePage.introLabel') }}
        </span>

        <h1>
          <span>{{ t('archivePage.titleFirst') }}</span>
          <span>{{ t('archivePage.titleSecond') }}</span>
        </h1>

        <p class="seitenbeschreibung">
          {{ t('archivePage.introDescription') }}
        </p>
      </div>
    </header>

    <section
      class="archiv-bereich"
      :aria-label="t('archivePage.galleryLabel')"
    >
      <div class="archiv-container">

        <div class="bereich-kopf">
          <div class="bereich-titel">
            <span class="bereich-nummer">01</span>

            <div>
              <span class="bereich-kicker">
                {{ t('archivePage.sectionKicker') }}
              </span>
              <h2>{{ t('archivePage.sectionTitle') }}</h2>
            </div>
          </div>

          <span class="bilder-anzahl">
            {{ archivBilder.length }}
            {{ archivBilder.length === 1
              ? t('archivePage.image')
              : t('archivePage.images') }}
          </span>
        </div>

        <div v-if="archivBilder.length" class="bilderraster">
          <button
            v-for="bild in archivBilder"
            :key="bild.id"
            class="galerie-karte"
            type="button"
            :aria-label="`${bild.titel} – ${t('archivePage.enlargeImage')}`"
            @click="ausgewaehltesBild = bild"
          >
            <div class="bildbereich">
              <img
                :src="bild.bild"
                :alt="bild.alt"
                loading="lazy"
              />

              <span class="bild-oeffnen" aria-hidden="true">
                <svg viewBox="0 0 24 24">
                  <path d="M7 17 17 7M7 7h10v10"></path>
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

          <h3>{{ t('archivePage.emptyTitle') }}</h3>
          <p>{{ t('archivePage.emptyDescription') }}</p>
        </div>

      </div>
    </section>

  <!-- Hinweis auf die Terminseite -->
    <section class="termine-hinweis">
      <div class="termine-hinweis-karte">
        <div class="termine-hinweis-text">
          <span class="termine-hinweis-label">
            {{ t('archivePage.eventsLabel') }}
          </span>

          <h2>{{ t('archivePage.eventsTitle') }}</h2>

          <p>{{ t('archivePage.eventsDescription') }}</p>
        </div>

        <RouterLink to="/termine" class="termine-hinweis-link">
          {{ t('archivePage.eventsButton') }}
          <span aria-hidden="true">↗</span>
        </RouterLink>
      </div>
    </section>

    <div class="zurueck-bereich">
      <div class="archiv-container">
        <a href="#top" class="zurueck-link">
          {{ t('archivePage.backToTop') }}
          <span aria-hidden="true">↑</span>
        </a>
      </div>
    </div>

    <Teleport to="body">
      <div
        v-if="ausgewaehltesBild"
        class="lightbox"
        role="dialog"
        aria-modal="true"
        :aria-label="t('archivePage.imageView')"
        @click.self="lightboxSchliessen"
      >
        <button
          class="lightbox-schliessen"
          type="button"
          :aria-label="t('archivePage.closeImageView')"
          @click="lightboxSchliessen"
        >
          <svg viewBox="0 0 24 24" aria-hidden="true">
            <path d="m18 6-12 12M6 6l12 12"></path>
          </svg>
        </button>

        <div class="lightbox-inhalt">
          <img
            :src="ausgewaehltesBild.bild"
            :alt="ausgewaehltesBild.alt"
          />
        </div>
      </div>
    </Teleport>

  </main>
</template>


<style scoped>
/* Allgemein */

.archiv-seite {
  min-height: 100vh;
  background: #f5f4ef;
  color: #1e222c;
}

.archiv-container {
  width: 100%;
  max-width: 1250px;
  margin: 0 auto;
}

/* Heller Kopfbereich */

.seitenkopf {
  padding: 3.5rem 7% 3rem;
  background: #f5f4ef;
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
  background: #d9a477;
}

.seitenkopf h1 {
  display: flex;
  flex-wrap: wrap;
  gap: 0.2em;
  margin: 1.2rem 0 1rem;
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

.seitenbeschreibung {
  max-width: 520px;
  margin: 1.5rem 0 0;
  color: #656b73;
  font-size: 1rem;
  line-height: 1.7;
}

/* Dunkler Galeriebereich */

.archiv-bereich {
  padding: 3rem 7% 4rem;
  background: #1e222c;
  color: #fff;
}

.bereich-kopf {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  margin-bottom: 2rem;
}

.bereich-titel {
  display: flex;
  align-items: center;
  gap: 15px;
}

.bereich-nummer {
  display: grid;
  width: 43px;
  height: 43px;
  flex-shrink: 0;
  place-items: center;
  border-radius: 50%;
  background: #d9a477;
  color: #1e222c;
  font-size: 0.9rem;
  font-weight: 800;
}

.bereich-kicker {
  color: #d9a477;
  font-size: 0.65rem;
  font-weight: 800;
  letter-spacing: 0.13em;
}

.bereich-titel h2 {
  margin: 4px 0 0;
  color: #fff;
  font-size: 1.65rem;
  font-weight: 800;
  letter-spacing: -0.045em;
}

.bilder-anzahl {
  padding: 8px 14px;
  border: 1px solid rgb(255 255 255 / 20%);
  border-radius: 30px;
  color: #e4e3df;
  font-size: 0.85rem;
  font-weight: 700;
}

/* Bilderraster */

.bilderraster {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 1.5rem;
}

.galerie-karte {
  display: block;
  min-width: 0;
  padding: 0;
  overflow: hidden;
  border: 4px solid #fff;
  border-radius: 17px 5px 17px 5px;
  background: #fff;
  cursor: pointer;
  transition: transform 0.25s ease, box-shadow 0.25s ease;
}

.galerie-karte:hover {
  transform: translateY(-5px);
  box-shadow: 0 15px 35px rgb(0 0 0 / 28%);
}

.bildbereich {
  position: relative;
  width: 100%;
  aspect-ratio: 1.3 / 1;
  overflow: hidden;
  background: #dce3ec;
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
  transform: scale(1.05);
}

.bild-oeffnen {
  position: absolute;
  right: 14px;
  bottom: 14px;
  display: grid;
  width: 42px;
  height: 42px;
  place-items: center;
  border-radius: 50%;
  background: #d9a477;
  color: #1e222c;
  opacity: 0;
  transform: translateY(6px);
  transition: opacity 0.2s ease, transform 0.2s ease;
}

.bild-oeffnen svg {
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

.galerie-karte:focus-visible {
  outline: 3px solid #d9a477;
  outline-offset: 5px;
}

/* Leerer Zustand */

.leerzustand {
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: 65px 20px;
  border: 1px dashed rgb(255 255 255 / 25%);
  border-radius: 17px 5px 17px 5px;
  background: rgb(255 255 255 / 4%);
  text-align: center;
}

.leer-icon {
  display: grid;
  width: 52px;
  height: 52px;
  place-items: center;
  border-radius: 45% 55% 50% 50%;
  background: #d9a477;
  color: #1e222c;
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
  color: #fff;
  font-size: 1.5rem;
  font-weight: 800;
  letter-spacing: -0.04em;
}

.leerzustand p {
  max-width: 420px;
  margin: 0;
  color: #c0c3c9;
  font-size: 0.95rem;
  line-height: 1.6;
}

/* Kachel zur Terminseite */

.termine-hinweis {
  padding: 3rem 7%;
  background: #f5f4ef;
}

.termine-hinweis-karte {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 2rem;
  max-width: 1250px;
  margin: 0 auto;
  padding: 2.2rem 2.5rem;
  border-radius: 25px 8px 25px 8px;
  background: #e8e5dc;
  box-shadow: 7px 7px 0 #d9a477;
}

.termine-hinweis-text {
  max-width: 650px;
}

.termine-hinweis-label {
  display: inline-block;
  margin-bottom: 0.7rem;
  color: #777659;
  font-size: 0.7rem;
  font-weight: 800;
  letter-spacing: 0.14em;
  text-transform: uppercase;
}

.termine-hinweis-text h2 {
  margin: 0 0 0.7rem;
  color: #1e222c;
  font-size: clamp(1.6rem, 3vw, 2.2rem);
  font-weight: 800;
  letter-spacing: -0.05em;
}

.termine-hinweis-text p {
  margin: 0;
  color: #555e69;
  font-size: 1rem;
  line-height: 1.8;
}

.termine-hinweis-link {
  display: inline-flex;
  flex-shrink: 0;
  align-items: center;
  justify-content: center;
  gap: 1rem;
  padding: 1rem 1.4rem;
  border-radius: 5px 15px 5px 15px;
  background: #1e222c;
  color: #fff;
  font-size: 0.9rem;
  font-weight: 700;
  text-decoration: none;
  transition: background 0.2s ease, transform 0.2s ease;
}

.termine-hinweis-link:hover {
  background: #4d648a;
  transform: translateY(-3px);
}

.termine-hinweis-link:focus-visible {
  outline: 3px solid #777659;
  outline-offset: 4px;
}

@media (max-width: 700px) {
  .termine-hinweis {
    padding: 2.5rem 1.25rem;
  }

  .termine-hinweis-karte {
    align-items: flex-start;
    flex-direction: column;
    padding: 1.7rem;
  }

  .termine-hinweis-text p {
    font-size: 0.95rem;
  }
}

/* Heller unterer Bereich */

.zurueck-bereich {
  padding: 2rem 7%;
  background: #f5f4ef;
}

.zurueck-link {
  display: inline-flex;
  align-items: center;
  gap: 9px;
  color: #4d648a;
  font-size: 0.9rem;
  font-weight: 700;
  text-decoration: none;
  transition: color 0.2s ease, gap 0.2s ease;
}

.zurueck-link:hover {
  gap: 15px;
  color: #777659;
}

.zurueck-link:focus-visible {
  outline: 2px solid #4d648a;
  outline-offset: 5px;
}

/* Lightbox */

.lightbox {
  position: fixed;
  z-index: 1000;
  inset: 0;
  display: grid;
  place-items: center;
  padding: 40px 24px;
  background: rgb(12 14 19 / 94%);
  backdrop-filter: blur(7px);
}

.lightbox-inhalt {
  width: min(100%, 1100px);
  max-height: 90vh;
  overflow: hidden;
  border: 4px solid #fff;
  border-radius: 17px 5px 17px 5px;
  background: #1e222c;
}

.lightbox-inhalt img {
  display: block;
  width: 100%;
  max-height: 90vh;
  object-fit: contain;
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
  transition: background 0.2s ease, color 0.2s ease;
}

.lightbox-schliessen:hover {
  background: #d9a477;
  color: #1e222c;
}

.lightbox-schliessen svg {
  width: 22px;
  height: 22px;
  fill: none;
  stroke: currentColor;
  stroke-width: 1.6;
  stroke-linecap: round;
}

.lightbox-schliessen:focus-visible {
  outline: 3px solid #d9a477;
  outline-offset: 4px;
}

/* Responsive */

@media (max-width: 850px) {
  .seitenkopf {
    padding: 3rem 6% 2.5rem;
  }

  .archiv-bereich {
    padding: 2.5rem 6% 3rem;
  }

  .zurueck-bereich {
    padding: 2rem 6%;
  }

  .bilderraster {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 600px) {
  .seitenkopf {
    padding: 2.5rem 1.25rem 2rem;
  }

  .archiv-bereich {
    padding: 2.5rem 1.25rem 3rem;
  }

  .zurueck-bereich {
    padding: 1.8rem 1.25rem;
  }

  .seitenkopf h1 {
    font-size: clamp(2.8rem, 11vw, 4rem);
  }

  .bereich-kopf {
    align-items: flex-start;
  }

  .bereich-titel h2 {
    font-size: 1.35rem;
  }

  .bilderraster {
    grid-template-columns: 1fr;
    gap: 1.2rem;
  }

  .bildbereich {
    aspect-ratio: 1.35 / 1;
  }

  .lightbox {
    padding: 70px 14px 20px;
  }

  .lightbox-schliessen {
    top: 14px;
    right: 16px;
  }
}

/* Barrierefreiheit */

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
