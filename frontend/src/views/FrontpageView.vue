<script setup lang="ts">
import { computed, defineAsyncComponent, ref } from 'vue'
import { CalendarDays, Lightbulb, Store, Users } from '@lucide/vue'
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
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseImage from '@/components/base/BaseImage.vue'
import BaseSection from '@/components/base/BaseSection.vue'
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

<!-- About us, part 1: the team on a dark band (Micky's redesign, rebuilt from the design system).
     Not the last section of the page, so dark is fine here -->
<BaseSection id="ueber-uns" tone="dark" class="about-team">
  <div class="team-intro">
    <div class="team-copy">
      <BaseHeading inverse eyebrow="Das Team hinter Print&Bite" title="Wir sind" highlight="Print & Bite!">
        <p>
          Eine Klasse, viele Ideen und ein gemeinsames Ziel: Wir machen aus Kreativität
          echte Produkte. Lerne die Menschen und Ideen hinter unserer Schülerfirma kennen.
        </p>
      </BaseHeading>

      <!-- The one call-to-action of this area: accent (terracotta), no arrow (styleguide) -->
      <BaseButton variant="accent" to="/ueber-uns" class="team-more">Mehr über uns</BaseButton>
    </div>

    <div class="team-photo">
      <BaseImage
        src="/images/artefakt/team-ha26b-gross.jpg"
        alt="Die Klasse HA26B, das Team hinter PRINT&BITE"
        ratio="4 / 3"
        frame="organic"
      />
      <!-- Two stickers in clearly different colours, mirrored: "Unser Team" on the top right corner,
           the caption on the bottom left corner; salt crumbs centred on the left edge -->
      <BaseSticker tone="terracotta" tilt="right" class="team-photo-badge">Unser Team</BaseSticker>
      <BaseSticker tone="cream" class="team-photo-caption">Team HA26B</BaseSticker>
      <BaseDecor kind="salt" size="sm" color="cream" class="team-photo-salt" />
    </div>
  </div>

  <ul class="team-facts">
    <li class="team-fact">
      <span class="team-fact-icon team-fact-icon--terracotta"><BaseIcon :icon="Users" /></span>
      <div>
        <h3>Eine Klasse.</h3>
        <p>Gemeinsam als HA26B.</p>
      </div>
    </li>
    <li class="team-fact">
      <span class="team-fact-icon team-fact-icon--blue"><BaseIcon :icon="Store" /></span>
      <div>
        <h3>Ein Unternehmen.</h3>
        <p>Von der Idee bis zum Verkauf.</p>
      </div>
    </li>
    <li class="team-fact">
      <span class="team-fact-icon team-fact-icon--cream"><BaseIcon :icon="Lightbulb" /></span>
      <div>
        <h3>Viele Ideen.</h3>
        <p>Kreativität trifft Praxis.</p>
      </div>
    </li>
  </ul>

  <!-- The three areas: light cards on the dark band, stepped like Micky's -->
  <div class="team-areas">
    <div class="team-areas-head">
      <BaseHeading inverse eyebrow="Unsere Bereiche" title="Drei Bereiche." highlight="Eine gemeinsame Idee.">
        <p>Unterschiedliche Produkte, kreative Ideen und ein gemeinsames Unternehmen.</p>
      </BaseHeading>
      <!-- Standalone link: text variant with the curl arrow (styleguide: curl only without border) -->
      <BaseButton variant="text" curl to="/produkte" class="team-areas-link">Zu unseren Produkten</BaseButton>
    </div>

    <ul class="team-area-grid">
      <li class="team-area">
        <div class="team-area-top">
          <span>01 / Print</span>
          <BaseDecor kind="salt" size="sm" color="terracotta" />
        </div>
        <h4>Print<span>.</span></h4>
        <p class="team-area-subtitle">Technologie &amp; Nachhaltigkeit</p>
        <p>Wir fertigen kreative Produkte im 3D-Druck und verwenden dafür ausschließlich recyceltes Plastik.</p>
      </li>
      <li class="team-area team-area--white">
        <div class="team-area-top">
          <span>02 / Bite</span>
          <BaseDecor kind="salt" size="sm" color="blue" />
        </div>
        <h4>Bite<span>.</span></h4>
        <p class="team-area-subtitle">Genuss aus eigener Herstellung</p>
        <p>Wir backen frische Pizzaschnecken selbst und bieten leckere Brezeln für den kleinen Hunger an.</p>
      </li>
      <li class="team-area">
        <div class="team-area-top">
          <span>03 / Handwerk</span>
          <BaseDecor kind="salt" size="sm" color="sage" />
        </div>
        <h4>Handwerk<span>.</span></h4>
        <p class="team-area-subtitle">Handwerk &amp; Kooperation</p>
        <p>Gemeinsam mit der BBS 2 vertreiben wir hochwertige, handwerklich gefertigte Holzprodukte.</p>
      </li>
    </ul>
  </div>
</BaseSection>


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
        <BaseCard tag="Sammeln" title="Kunststoffreste." class="process-card">
          <p>Fehldrucke und andere Reste aus dem 3D-Druck werden gesammelt.</p>
        </BaseCard>

        <BaseCard tag="Aufbereiten" title="Neues Granulat." class="process-card">
          <p>Das Material wird sortiert und zerkleinert, sodass es weiterverarbeitet werden kann.</p>
        </BaseCard>

        <BaseCard tag="Wiederverwenden" title="Neues Filament." class="process-card">
          <p>Aus dem aufbereiteten Kunststoff wird neues Filament für den 3D-Druck hergestellt.</p>
        </BaseCard>
      </div>
    </div>
  </div>

  <!-- Styleguide card (BaseCard); the "?" blob stays as the section's playful accent -->
  <BaseCard tag="Wissen entdecken" title="Plastik, Meer und du." class="sustainability-quiz">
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

<!-- Contact call-to-action. Own cream section, since the last section before the footer is never
     dark (it would merge with the footer); a white card like the notes on Termine/Archiv -->
<BaseSection tone="cream" class="contact-cta">
  <div class="contact-card">
    <BaseHeading eyebrow="Kontakt" title="Noch Fragen?" highlight="Kontaktiere uns.">
      <p>
        Ob zu unseren Produkten, Terminen oder unserer Schülerfirma:
        Schreib uns einfach, wir melden uns bei dir.
      </p>
    </BaseHeading>
    <BaseButton variant="primary" to="/kontakt" class="contact-button">Zum Kontaktformular</BaseButton>
  </div>
</BaseSection>
  </main>
</template>


<style scoped src="../assets/css/home/home.css"></style>
<style scoped src="../assets/css/home/hero.css"></style>
<style scoped src="../assets/css/home/sustainability.css"></style>
<style scoped src="../assets/css/home/events.css"></style>
<style scoped src="../assets/css/home/team.css"></style>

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
