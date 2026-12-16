<script setup lang="ts">
import { computed } from 'vue'
import type { PublicEvent } from '@/api/events'
import { useEventList } from '@/composables/useEventList'
import { formatEventWhen, parseLocalDate } from '@/utils/eventDates'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseDecor from '@/components/base/BaseDecor.vue'
import BaseImage from '@/components/base/BaseImage.vue'
import BaseSticker from '@/components/base/BaseSticker.vue'

/* The next three events from the API (already sorted, soonest first) */
const { events, loading, failed } = useEventList('upcoming')
const upcomingEvents = computed(() => events.value.slice(0, 3))

/* Day and short month for the event cards */
function getDay(event: PublicEvent): number {
  return parseLocalDate(event.startDate).getDate()
}

const MONTHS = ['JAN', 'FEB', 'MÄR', 'APR', 'MAI', 'JUN', 'JUL', 'AUG', 'SEP', 'OKT', 'NOV', 'DEZ']

function getMonth(event: PublicEvent): string {
  return MONTHS[parseLocalDate(event.startDate).getMonth()] ?? ''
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
        <BaseButton variant="primary" href="#produkte">Unsere Produkte entdecken</BaseButton>
        <BaseButton variant="secondary" href="#ueber-uns">Unser Team kennenlernen</BaseButton>
      </div>

      <div class="hero-visual">
        <div class="hero-shapes">
          <div class="hero-shape hero-shape-main"></div>
      </div>

      <img
        src="/images/hero_image.png"
        alt="Produkte von PRINT&BITE"
        class="hero-image"
     />
    </div>

    </div>
  </div>
</section>

<!-- Product teaser -->
<section id="produkte" class="products-section">
  <div class="products-teaser-container">

    <div class="products-teaser-heading">
      <div>
        <span class="eyebrow">UNSERE PRODUKTWELT</span>
        <h2>
          Kreative Ideen.
          <span>Handgemacht & durchdacht.</span>
        </h2>
      </div>

      <p>
        Von nachhaltigen 3D-Druck-Produkten bis zu handgefertigten
        Holzarbeiten - bei uns treffen verschiedene Ideen und
        Fähigkeiten aufeinander.
      </p>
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

          <span class="teaser-number">01 / PRINT</span>
          <span class="teaser-decoration print-decoration">✳</span>
          <span class="teaser-word">PRINT</span>
          <span class="teaser-tag">TECHNOLOGIE & NACHHALTIGKEIT</span>
        </div>

        <div class="teaser-info">
          <div>
            <h3>Aus Ideen wird etwas Greifbares.</h3>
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

          <span class="teaser-number">02 / HANDWERK</span>
          <span class="teaser-decoration handwerk-decoration">✳</span>
          <span class="teaser-word">HANDWERK</span>
          <span class="teaser-tag">KOOPERATION MIT DER BBS II</span>
        </div>

        <div class="teaser-info">
          <div>
            <h3>Mit Liebe zum Detail gefertigt.</h3>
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
  <div class="sustainability-layout">
    <div class="sustainability-copy">
      <p class="eyebrow eyebrow--inverse">NACHHALTIGKEIT NEU GEDACHT</p>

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
        kann, zeigt beispielsweise die Recyclingfabrik aus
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

      <div class="process-grid">
        <article class="process-card">
          <div class="process-image">
            <!-- PLACEHOLDER: was an external image (ndr.de); own photo follows -->
            <BaseImage alt="Platzhalter: Foto von gesammelten Resten aus dem 3D-Druck folgt" frame="plain" class="process-placeholder" />
            <span class="process-number">01</span>
          </div>

          <div class="process-info">
            <span class="process-step-label">SAMMELN</span>
            <h3>Kunststoffreste</h3>
            <p>
              Fehldrucke und andere Reste aus dem 3D-Druck
              werden gesammelt.
            </p>
          </div>
        </article>

        <article class="process-card">
          <div class="process-image">
            <!-- PLACEHOLDER: was an external image (die-region.de); own photo follows -->
            <BaseImage alt="Platzhalter: Foto von zerkleinertem Kunststoff folgt" frame="plain" class="process-placeholder" />
            <span class="process-number">02</span>
          </div>

          <div class="process-info">
            <span class="process-step-label">AUFBEREITEN</span>
            <h3>Neues Granulat</h3>
            <p>
              Das Material wird sortiert und zerkleinert,
              sodass es weiterverarbeitet werden kann.
            </p>
          </div>
        </article>

        <article class="process-card">
          <div class="process-image">
            <!-- PLACEHOLDER: was an external image (colorfabb.com); own photo follows -->
            <BaseImage alt="Platzhalter: Foto einer Rolle mit recyceltem Filament folgt" frame="plain" class="process-placeholder" />
            <span class="process-number">03</span>
          </div>

          <div class="process-info">
            <span class="process-step-label">WIEDERVERWENDEN</span>
            <h3>Neues Filament</h3>
            <p>
              Aus dem aufbereiteten Kunststoff wird neues
              Filament für den 3D-Druck hergestellt.
            </p>
          </div>
        </article>
      </div>
    </div>
  </div>

  <div class="sustainability-quiz">
    <div class="quiz-copy">
      <span class="eyebrow">WISSEN ENTDECKEN</span>
      <h3>Wie gut kennst du dich mit Plastik und Wasser aus?</h3>
      <p>
        Teste dein Wissen und entdecke spannende Fakten
        rund um Recycling und den bewussten Umgang mit Ressourcen.
      </p>
    </div>

    <div class="quiz-decoration" aria-hidden="true">
      <span>?</span>
    </div>
  </div>
</section>



<!-- Upcoming events section -->
<section class="events-preview-section">
  <div class="events-preview-heading">
    <div class="events-heading-copy">
      <p class="eyebrow">TERMINE & VERANSTALTUNGEN</p>
      <h2>
        Wir sehen uns
        <span>demnächst!</span>
      </h2>
      <p class="events-intro">
        Ob Verkaufsaktion, Messe oder besondere Veranstaltung –
        hier erfährst du, wo du PRINT&BITE als Nächstes treffen kannst.
      </p>
    </div>

    <!-- Standalone link beside the heading: text link with the curl arrow (styleguide: curl only without border) -->
    <BaseButton variant="text" curl to="/termine" class="all-events-link">Alle Termine entdecken</BaseButton>
  </div>

  <!-- While loading, nothing; if the API fails, the section points to the Termine page instead of claiming there are none -->
  <div v-if="loading" class="events-preview-grid" aria-hidden="true"></div>

  <div v-else-if="upcomingEvents.length > 0" class="events-preview-grid">
    <article
      v-for="(event, index) in upcomingEvents"
      :key="event.id"
      class="event-preview-card"
    >
      <div class="event-card-top">
        <span class="event-card-index">
          0{{ index + 1 }} / 0{{ upcomingEvents.length }}
        </span>
        <span class="event-card-mark" aria-hidden="true">✳</span>
      </div>

      <div class="event-date">
        <span class="event-day">{{ getDay(event) }}</span>
        <span class="event-month">{{ getMonth(event) }}</span>
      </div>

      <div class="event-details">
        <h3>{{ event.name }}</h3>

        <div class="event-meta">
          <!-- Several days: the whole span, each time after its day -->
          <span v-if="event.endDate !== null && event.endDate !== event.startDate">
            <span class="event-meta-icon" aria-hidden="true">◷</span>
            {{ formatEventWhen(event) }}
          </span>

          <span v-else-if="event.startTime">
            <span class="event-meta-icon" aria-hidden="true">◷</span>
            {{ event.startTime }}
            <template v-if="event.endTime">
              – {{ event.endTime }}
            </template>
          </span>

          <span>
            <span class="event-meta-icon" aria-hidden="true">⌖</span>
            {{ event.location }}
          </span>
        </div>

        <p v-if="event.description" class="event-description">
          {{ event.description }}
        </p>
      </div>

      <div class="event-card-bottom">
        <span>PRINT&BITE · HA26B</span>
      </div>
    </article>
  </div>

  <div v-else-if="failed" class="no-events">
    <span class="no-events-symbol" aria-hidden="true">✳</span>
    <p>Die Termine konnten gerade nicht geladen werden.</p>
    <span>Alle Termine findest du in der Terminübersicht.</span>
  </div>

  <div v-else class="no-events">
    <span class="no-events-symbol" aria-hidden="true">✳</span>
    <p>Aktuell sind keine kommenden Termine geplant.</p>
    <span>Schau gerne später wieder vorbei!</span>
  </div>

  <div class="events-preview-footer">
    <span>Wir freuen uns darauf, dich bei unseren Veranstaltungen zu sehen.</span>
    <!-- Same target as "Alle Termine entdecken" above: plain text link, the curl stays with that one -->
    <BaseButton variant="text" to="/termine">Zur vollständigen Terminübersicht</BaseButton>
  </div>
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
        <span class="eyebrow">DAS TEAM HINTER PRINT & BITE</span>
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
