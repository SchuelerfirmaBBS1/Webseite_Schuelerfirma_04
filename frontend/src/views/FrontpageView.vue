<script setup lang="ts">
import { computed, defineAsyncComponent, ref } from 'vue'
import { CalendarDays } from '@lucide/vue'
import type { PublicEvent } from '@/api/events'
import { useEventList } from '@/composables/useEventList'
import { mainPhoto, photoAlt, photosOf } from '@/utils/eventPhotos'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseDecor from '@/components/base/BaseDecor.vue'
import BaseLightbox from '@/components/base/BaseLightbox.vue'
import BasePolaroid from '@/components/base/BasePolaroid.vue'
import EventInfo from '@/components/events/EventInfo.vue'
import EventMeta from '@/components/events/EventMeta.vue'
import BaseModal from '@/components/base/BaseModal.vue'
import BaseCard from '@/components/base/BaseCard.vue'
import BaseShape from '@/components/base/BaseShape.vue'
import BaseSticker from '@/components/base/BaseSticker.vue'

/* The next three events from the API (already sorted, soonest first) */
const { events, loading, failed } = useEventList('upcoming')
/* At most two: the third place is always the polaroid that links to all events */
const upcomingEvents = computed(() => events.value.slice(0, 2))

/* The event shown in the lightbox: its photos (main photo first) and its full text */
const shownEvent = ref<PublicEvent | null>(null)
const eventOpen = ref(false)
const eventImages = computed(() =>
  shownEvent.value
    ? photosOf(shownEvent.value).map((image, index) => ({
        src: image.url,
        alt: photoAlt(image, shownEvent.value!, index),
      }))
    : [],
)

function showEvent(event: PublicEvent) {
  shownEvent.value = event
  eventOpen.value = true
}

function openLabel(event: PublicEvent): string {
  const count = event.images.length
  if (count === 0) return `Infos zu ${event.name} ansehen`
  return `${count === 1 ? 'Foto' : `${count} Fotos`} und Infos zu ${event.name} ansehen`
}

/* Water quiz in a full-screen modal; its code and questions load on the first opening */
const WaterQuiz = defineAsyncComponent(() => import('@/components/quiz/WaterQuiz.vue'))
const quizOpen = ref(false)
const quizLoaded = ref(false)

function openQuiz() {
  quizLoaded.value = true
  quizOpen.value = true
}
</script>

<template>
  <main class="home">


<section class="hero">
  <div class="hero-content">

    <!-- LEFT SIDE -->
    <div class="hero-copy">
      <div class="hero-heading-row">
        <!-- The page title (was a div, so the front page had no h1) -->
        <h1 class="hero-heading">
          <span class="headline-one">GUTE</span>
          <span class="headline-two">IDEEN.</span>
          <span class="headline-three">SELBST</span>
          <span class="headline-four">GEMACHT.</span>
        </h1>
      </div>
      <div class="hero-actions">
        <!-- Styleguide: one primary per area, the second action secondary; primary never has an arrow -->
        <BaseButton variant="primary" to="/produkte">Unsere Produkte entdecken</BaseButton>
        <BaseButton variant="secondary" href="#ueber-uns">Unser Team kennenlernen</BaseButton>
      </div>
    </div>

    <!-- RIGHT SIDE: own grid column (Micky's redesign; it used to sit inside the copy, pushed off screen) -->
    <div class="hero-visual">
      <div class="hero-shapes" aria-hidden="true">
        <BaseShape variant="solid" color="white" class="hero-shape hero-shape-main" />
        <BaseShape variant="solid" color="terracotta" class="hero-shape hero-shape-orange" />
      </div>

      <img
        src="/images/hero_image.png"
        alt="Produkte von PRINT&BITE"
        class="hero-image"
      />
    </div>

  </div>
</section>

<!-- Product teaser -->
<section id="produkte" class="products-section">
  <div class="products-teaser-container">

    <div class="products-teaser-heading">
      <div>
        <span class="eyebrow">Produkte</span>
        <h2>
          Kreative Ideen.
          <span>Handgemacht & durchdacht.</span>
        </h2>
      </div>
    </div>

    <div class="products-teaser-grid">

      <!-- PRINT -->
      <article class="products-teaser-card print-teaser">
        <div class="teaser-visual">
          <img
            class="teaser-image"
            src="/images/3D-Druck.png"
            alt="3D-gedrucktes Objekt neben einem 3D-Drucker"
            loading="lazy"
          />
          <div class="teaser-image-overlay"></div>

          <span class="teaser-word">PRINT</span>
          <span class="teaser-tag">TECHNOLOGIE & NACHHALTIGKEIT</span>
        </div>

        <div class="teaser-info">
          <div>
            <!-- The whole card links to the product page via this stretched title link -->
            <h3><RouterLink to="/produkte" class="teaser-link">Aus Ideen wird etwas Greifbares.</RouterLink></h3>
            <p>
              Wir verwandeln recycelten Kunststoff in neue,
              praktische und kreative 3D-Druck-Produkte.
            </p>
          </div>
          <span class="teaser-arrow" aria-hidden="true"></span>
        </div>
      </article>

      <!-- HANDWERK -->
      <article class="products-teaser-card handwerk-teaser">
        <div class="teaser-visual">
          <img
            class="teaser-image"
            src="/images/Handwerk.png"
            alt="Handgefertigte Holzfiguren und Holzarbeiten"
            loading="lazy"
          />
          <div class="teaser-image-overlay"></div>

          <span class="teaser-word">HANDWERK</span>
          <span class="teaser-tag">KOOPERATION MIT DER BBS II</span>
        </div>

        <div class="teaser-info">
          <div>
            <h3><RouterLink to="/produkte" class="teaser-link">Mit Liebe zum Detail gefertigt.</RouterLink></h3>
            <p>
              Gemeinsam mit der BBS II bieten wir handgefertigte
              Holzprodukte an, bei denen Kreativität und
              handwerkliches Können zusammenkommen.
            </p>
          </div>
          <span class="teaser-arrow" aria-hidden="true"></span>
        </div>
      </article>

    </div>

    <!-- BITE -->
    <div class="products-bite-note">

      <div class="bite-note-copy">
        <span class="bite-note-label">UND NATÜRLICH AUCH BITE</span>
        <p>
          Neben unseren Produkten gibt es bei uns auch selbstgemachte
          Snacks und Backwaren – frisch zubereitet und mit viel Freude
          gemacht.
        </p>
      </div>

      <span class="bite-note-word">BITE</span>
    </div>

  </div>
</section>



<!-- Sustainability section -->
<section class="sustainability-section">
  <BaseShape variant="outline" color="cream" class="sustainability-outline" />
  <BaseShape variant="circle" color="blue" class="sustainability-circle" />
  <div class="sustainability-layout">
    <div class="sustainability-copy">
      <p class="eyebrow eyebrow--inverse">Nachhaltigkeit</p>

      <h2>
        Aus Alt wird
        <span>etwas Neues.</span>
      </h2>

      <p class="sustainability-lead">
        Nachhaltigkeit beginnt bei den Materialien.
      </p>

      <p class="sustainability-description">
        Für unsere PRINT-Produkte verwenden wir recyceltes
        Kunststofffilament. So werden bereits verwendete
        Kunststoffe zur Grundlage für neue kreative Ideen.
      </p>

      <p class="sustainability-description">
        Wie aus Kunststoffresten wieder neues Filament entstehen
        kann, zeigt die Recyclingfabrik aus
        Braunschweig.
      </p>

      <!-- Standalone link: text variant with the curl arrow (styleguide example) -->
      <BaseButton
        variant="text"
        curl
        href="https://www.recyclingfabrik.com/"
        target="_blank"
        rel="noopener noreferrer"
        class="sustainability-link"
      >
        Die Recyclingfabrik kennenlernen
      </BaseButton>
    </div>

    <div class="recycling-process">

      <!-- Styleguide cards without media (BaseCard); the tilts and stepped heights stay from the collage -->
      <div class="process-grid">
        <BaseCard tag="Sammeln" title="Kunststoffreste" class="process-card">
          <p>Fehldrucke und andere Reste aus dem 3D-Druck werden gesammelt.</p>
        </BaseCard>

        <BaseCard tag="Aufbereiten" title="Neues Granulat" class="process-card">
          <p>Das Material wird sortiert und zerkleinert, sodass es weiterverarbeitet werden kann.</p>
        </BaseCard>

        <BaseCard tag="Wiederverwenden" title="Neues Filament" class="process-card">
          <p>Aus dem aufbereiteten Kunststoff wird neues Filament für den 3D-Druck hergestellt.</p>
        </BaseCard>
      </div>
    </div>
  </div>

  <!-- Styleguide card (BaseCard); the "?" blob stays as the section's playful accent -->
  <BaseCard tag="Wissen entdecken" title="Plastik, Meer und du" class="sustainability-quiz">
    <p>
      Wir drucken mit recyceltem Kunststoff, weil Plastik nicht ins Meer gehört.
      Wie viel weißt du darüber? Finde es im Wasser-Quiz heraus!
    </p>

    <BaseButton variant="primary" class="quiz-start" @click="openQuiz">Quiz starten</BaseButton>

    <div class="quiz-decoration" aria-hidden="true">
      <span>?</span>
    </div>
  </BaseCard>

  <!-- The quiz opens full screen in place; loaded only when it is opened the first time -->
  <BaseModal v-model:open="quizOpen" size="full" eyebrow="Wissen entdecken" title="Wasserspiel-Quiz">
    <WaterQuiz v-if="quizLoaded" />
  </BaseModal>
</section>



<!-- Upcoming events section -->
<section class="events-preview-section">
  <div class="events-preview-heading">
    <div class="events-heading-copy">
      <p class="eyebrow">Termine</p>
      <h2>
        Wir sehen uns
        <span>demnächst!</span>
      </h2>
      <p class="events-intro">
        Ob Verkaufsaktion, Messe oder besondere Veranstaltung –
        hier erfährst du, wo du PRINT&BITE als Nächstes treffen kannst.
      </p>
    </div>
  </div>

  <!-- While loading, nothing; if the API fails, the section points to the Termine page instead of claiming there are none -->
  <div v-if="loading" class="events-preview-grid" aria-hidden="true"></div>

  <!-- Polaroids like in the archive (at most two; a click shows the photos, if any, and the full
       text), and always last one with a grey empty frame that links to all events -->
  <div v-else class="events-preview-grid">
    <BasePolaroid
      v-for="(event, i) in upcomingEvents"
      :key="event.id"
      :title="event.name"
      :date="event.startDate"
      :description="event.description ?? undefined"
      :src="mainPhoto(event)?.url"
      :alt="mainPhoto(event) ? photoAlt(mainPhoto(event)!, event, 0) : ''"
      :photo-count="event.images.length"
      :tilt="i % 2 === 0 ? 'left' : 'right'"
      :open-label="openLabel(event)"
      @open="showEvent(event)"
    >
      <EventMeta :event="event" />
    </BasePolaroid>

    <!-- No events (or the API failed): a note in place of the cards; with nothing planned it takes
         the whole row, since there is nothing to discover on the Termine page either -->
    <div v-if="upcomingEvents.length === 0" class="no-events" :class="{ 'no-events--alone': !failed }">
      <BaseDecor kind="salt" class="no-events-symbol" />
      <template v-if="failed">
        <p>Die Termine konnten gerade nicht geladen werden.</p>
        <span>Alle Termine findest du in der Terminübersicht.</span>
      </template>
      <template v-else>
        <p>Aktuell sind keine kommenden Termine geplant.</p>
        <span>Schau gerne später wieder vorbei!</span>
      </template>
    </div>

    <BasePolaroid
      v-if="upcomingEvents.length > 0 || failed"
      title="Alle Termine entdecken"
      to="/termine"
      muted
      :icon="CalendarDays"
      :tilt="upcomingEvents.length % 2 === 0 ? 'left' : 'right'"
      class="all-events-polaroid"
    >
      <!-- The salt crumbs, as in the note for "no events" -->
      <template #placeholder>
        <BaseDecor kind="salt" class="all-events-crumbs" />
      </template>
    </BasePolaroid>
  </div>

  <BaseLightbox v-model:open="eventOpen" :images="eventImages" :title="shownEvent?.name ?? ''">
    <template v-if="shownEvent" #info>
      <EventInfo :event="shownEvent" />
    </template>
  </BaseLightbox>

  <!-- Standalone link at the very bottom: text link with the curl arrow (styleguide: curl only without border) -->
  <BaseButton variant="text" curl to="/archiv" class="archive-link">Vergangene Termine im Archiv</BaseButton>

</section>



<!-- About us section -->
<section id="ueber-uns" class="about-section">
  <div class="about-container">

    <div class="about-intro">
      <div class="about-photo">
        <!-- Big swirl behind the photo's top left corner, peeking out -->
        <BaseDecor kind="swirl" size="lg" class="about-photo-swirl" />
        <!-- Same team photo as on the about page -->
        <img
          src="/images/artefakt/team-ha26b-gross.jpg"
          alt="Die Klasse HA26B, das Team hinter PRINT&BITE"
        />
        <BaseSticker tilt="left" class="about-photo-caption">Das Team hinter Print & Bite</BaseSticker>
      </div>

      <div class="about-intro-copy">
        <span class="eyebrow">Über uns</span>
        <h2>Wir sind <span>Print & Bite!</span></h2>

        <p>
          Die Schülerfirma der Klasse HA26B an der einjährigen
          Berufsfachschule Wirtschaft mit dem Schwerpunkt Handel und IT
          an der BBS 1 in Lüneburg.
        </p>

        <p class="about-name">
          Der Name ist bei uns Programm:
        </p>

        <p>
          Wir verbinden moderne Technologie mit leckerem Genuss und
          handgemachter Qualität.
        </p>

        <!-- Standalone link: text link with the curl arrow (styleguide: curl only without border) -->
        <BaseButton variant="text" curl to="/ueber-uns" class="about-more-link">Mehr über uns</BaseButton>
      </div>
    </div>

    <div class="about-who">
      <span class="eyebrow">WER WIR SIND</span>
      <h3>Eine Klasse. Ein Unternehmen. Viele Ideen.</h3>

      <p>
        Hinter Print & Bite steht die gesamte Klasse HA26B. Als angehende
        Spezialisten für Handel und IT lernen wir Wirtschaft nicht nur aus
        Büchern, sondern führen unser eigenes reales Unternehmen. Von der
        technischen Umsetzung im 3D-Druck über das Backen in der Küche bis
        hin zum Verkauf und dem Marketing liegt alles komplett in unserer Hand.
      </p>
    </div>

    <div class="about-areas">
      <div class="about-areas-heading">
        <span class="eyebrow">WAS WIR MACHEN</span>
        <h3>Drei Bereiche, eine gemeinsame Idee.</h3>
        <p>
          Unsere Schülerfirma teilt sich in drei kreative und nachhaltige
          Bereiche auf:
        </p>
      </div>

      <div class="about-area-grid">
        <article class="about-area-card">
          <span class="about-area-number">01</span>
          <h4>Print</h4>
          <span class="about-area-subtitle">Technologie & Nachhaltigkeit</span>
          <p>
            Wir fertigen moderne Produkte im 3D-Druck, für die wir
            ausschließlich recyceltes Plastik verwenden. Nachhaltigkeit
            steht bei uns im Fokus!
          </p>
        </article>

        <article class="about-area-card">
          <span class="about-area-number">02</span>
          <h4>Bite</h4>
          <span class="about-area-subtitle">Genuss aus eigener Herstellung</span>
          <p>
            Für den perfekten Snack zwischendurch backen wir frische
            Pizzaschnecken selbst und bieten leckere Brezeln an.
          </p>
        </article>

        <article class="about-area-card">
          <span class="about-area-number">03</span>
          <h4>Kooperation & Handwerk</h4>
          <span class="about-area-subtitle">Gemeinsam etwas schaffen</span>
          <p>
            In enger Zusammenarbeit mit der BBS 2 vertreiben wir außerdem
            hochwertige handwerklich Holzprodukte.
          </p>
        </article>
      </div>
    </div>

    <div class="about-why">
      <div class="about-why-heading">
        <span class="eyebrow eyebrow--inverse">WARUM WIR DAS MACHEN</span>
        <h3>Mehr als nur Unterricht.</h3>
      </div>

      <div class="about-why-copy">
        <p>
          Durch den Schwerpunkt Handel und IT verbinden wir kaufmännisches
          Wissen mit digitaler Praxis. Wir lernen, wie man Produkte
          kalkuliert, Kunden begeistert und nachhaltige Prozesse umsetzt.
          Die Schülerfirma ist für uns als Klasse HA26B der perfekte Start
          in die berufliche Zukunft, bei dem wir als Team zusammenwachsen
          und echte Verantwortung übernehmen.
        </p>

        <p class="about-closing">
          Unterstützt unsere Schülerfirma und probiert unsere Produkte –
          wir freuen uns auf euch!
        </p>
      </div>
    </div>

  </div>
</section>
  </main>
</template>


<style scoped src="../assets/css/home/home.css"></style>
<style scoped src="../assets/css/home/hero.css"></style>
<style scoped src="../assets/css/home/products.css"></style>
<style scoped src="../assets/css/home/sustainability.css"></style>
<style scoped src="../assets/css/home/events.css"></style>
<style scoped src="../assets/css/home/about.css"></style>

<style scoped>
/* Page-specific responsive rules (the rest lives in assets/css/home/) */
@media (max-width: 1000px) {
  .hero-content {
    gap: var(--space-lg);
  }

  .events-preview-grid {
    grid-template-columns: 1fr;
  }

  .event-preview-card {
    min-height: auto;
  }
}

@media (prefers-reduced-motion: reduce) {
  .event-preview-card {
    transition: none;
  }
}
</style>
