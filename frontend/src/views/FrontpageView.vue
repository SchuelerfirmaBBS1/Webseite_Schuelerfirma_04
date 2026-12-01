<script setup lang="ts">
/**
 * Front page. Calm and readable: left-aligned text, short lines, one strong shape in the
 * hero and quiet sections after it. Colours, fonts and Base components come from the
 * design system; the composition is the page's own.
 * Sections: hero, #produkte (three areas), #print, #handwerk, #bite, #termine, #ueber-uns.
 * Header and footer link to #produkte and #ueber-uns, so keep those ids.
 */
import { computed } from 'vue'
import { CalendarDays, Croissant, Hammer, Printer } from '@lucide/vue'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseDecor from '@/components/base/BaseDecor.vue'
import BaseFrame from '@/components/base/BaseFrame.vue'
import BaseSticker from '@/components/base/BaseSticker.vue'
import BaseEventList from '@/components/base/BaseEventList.vue'
import BaseCard from '@/components/base/BaseCard.vue'
import BaseCardGrid from '@/components/base/BaseCardGrid.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseImage from '@/components/base/BaseImage.vue'
import BaseInfoCard from '@/components/base/BaseInfoCard.vue'
import BaseMediaText from '@/components/base/BaseMediaText.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import BaseSectionHead from '@/components/base/BaseSectionHead.vue'
import BaseSlider, { type SliderImage } from '@/components/base/BaseSlider.vue'
import { events } from '@/data/events'
import { getUpcomingEvents } from '@/utils/upcomingEvents'

/** The next three events; the date is read once when the page is set up */
const upcomingEvents = computed(() => getUpcomingEvents(events, new Date()))

const nextEvent = computed(() => upcomingEvents.value[0])


/** Print slider: cut-outs on white, padded to squares so all slides look alike */
const printImages: SliderImage[] = [
  {
    src: '/images/artefakt/print-anhaenger-haelften.jpg',
    alt: 'Acht Hälften von Freundschafts-Schlüsselanhängern aus dem 3D-Drucker in Beige, Orange, Rosa und Rot, je zwei passen zusammen',
  },
  {
    src: '/images/artefakt/print-anhaenger-rot-paar.jpg',
    alt: 'Zwei rote Anhänger-Hälften, eine mit erhabenem Herz, eine mit ausgeschnittenem Herz',
  },
  {
    src: '/images/artefakt/print-herz-rosa-lila.jpg',
    alt: 'Herz-Schlüsselanhänger aus einer rosa und einer lila Hälfte, zusammengesteckt',
  },
  {
    src: '/images/artefakt/print-herzen-reihe.jpg',
    alt: 'Vier Herz-Schlüsselanhänger nebeneinander in Beige, Rosa, Orange und Rot',
  },
  {
    src: '/images/artefakt/print-anhaenger-gruen-eckig.jpg',
    alt: 'Grüner eckiger Anhänger aus dem 3D-Drucker mit Karabiner',
  },
  {
    src: '/images/artefakt/print-anhaenger-gruen-rund.jpg',
    alt: 'Grüner runder Anhänger aus dem 3D-Drucker mit Schlüsselring',
  },
]

/** Handwerk slider: overview photo first, then single products cut out on white */
const handwerkImages: SliderImage[] = [
  {
    src: '/images/artefakt/handwerk-uebersicht-gross.jpg',
    alt: 'Holzprodukte der BBS II vor einer weißen Wand: Garderobe in Pinguinform, Regale und ein Tablett',
  },
  { src: '/images/artefakt/handwerk-pinguin.jpg', alt: 'Garderobe aus Holz in Pinguinform mit Holzhaken' },
  { src: '/images/artefakt/handwerk-koffer.jpg', alt: 'Aufgeklappter Holzkoffer mit Griff' },
  { src: '/images/artefakt/handwerk-regal.jpg', alt: 'Kleines Wandregal aus Holz mit zwei Ablagen' },
]

const recyclingSteps = [
  { title: 'Sammeln', text: 'Fehldrucke und Kunststoffreste aus dem 3D-Druck werden gesammelt.' },
  { title: 'Aufbereiten', text: 'Sortiert und zerkleinert wird daraus Granulat.' },
  { title: 'Drucken', text: 'Aus dem Granulat entsteht neues Filament für unsere Anhänger.' },
]
</script>

<template>
  <main class="alt">
    <!-- Hero: text left, one large blob photo right (stacked on phones, text first) -->
    <BaseSection as="header" tone="cream">
      <div class="hero">
        <div class="hero__copy enter">
          <BaseHeading
            :level="1"
            eyebrow="PRINT & BITE"
            title="Gedruckt, gebaut"
            highlight="und gebacken."
          >
            <p>
              Die Klasse HA26B verkauft als PRINT&amp;BITE Schlüsselanhänger aus dem
              3D&#8209;Drucker, Holzprodukte aus der BBS&nbsp;II und selbst gebackene Pizzaschnecken.
            </p>
          </BaseHeading>

          <div class="hero__actions">
            <BaseButton variant="primary" href="#termine" arrow>Nächsten Stand finden</BaseButton>
            <BaseButton variant="secondary" href="#produkte">Bereiche ansehen</BaseButton>
          </div>

          <BaseInfoCard v-if="nextEvent" as="p" label="Nächster Stand" :icon="CalendarDays">
            <time :datetime="nextEvent.iso">{{ nextEvent.label }}</time>
            <template #detail>{{ nextEvent.name }}, {{ nextEvent.location }}</template>
          </BaseInfoCard>
        </div>

        <!-- Collage like on the main front page, but larger: big round frame top left,
             smaller one overlapping its lower right, sticker top left, star top right -->
        <div class="hero__art enter enter--delay">
          <!-- The graffiti is cut out on white and padded to a square, so it fits inside the
               round frame in full; the keychain photo is a plain square crop, cut at the edges -->
          <BaseFrame
            src="/images/artefakt/graffiti-print-bite.jpg"
            alt="Schriftzug PRINT&BITE als orangefarbenes Graffiti, von Hand mit Marker gezeichnet"
            plate="blue"
            class="hero__frame-main"
          />
          <BaseFrame
            src="/images/artefakt/print-herz-anhaenger-reihe.jpg"
            alt="Herz-Schlüsselanhänger aus dem 3D-Drucker in verschiedenen Farben"
            plate="terracotta"
            tilt="right"
            label="Print"
            label-tone="blue"
            class="hero__frame-side"
          />
          <!-- Two stickers in the hero on purpose (user decision: all pills are stickers now);
               the frame label is blue and the note terracotta, so they clearly differ -->
          <!-- Big pizza snail swirl behind both frames, peeking out at the top right, so the
               photos look stacked on it -->
          <BaseDecor kind="swirl" size="lg" class="hero__swirl" />
          <BaseSticker tilt="right" class="hero__sticker">Aus recyceltem Filament</BaseSticker>
        </div>
      </div>
    </BaseSection>

    <!-- The three areas as cards with an icon on cream; each whole card jumps to its section -->
    <BaseSection id="produkte" tone="light" class="anchor">
      <BaseHeading eyebrow="Unser Stand" title="Drei Bereiche an einem Stand">
        <p>Kaufen kannst du alles an unseren Verkaufsständen in der Schule und auf Veranstaltungen.</p>
      </BaseHeading>

      <BaseCardGrid as="ul" :columns="3" class="areas">
        <li>
          <BaseCard tag="Print" title="Schlüsselanhänger" href="#print" :icon="Printer">
            <p>Aus dem 3D-Drucker, gedruckt mit recyceltem Filament.</p>
          </BaseCard>
        </li>
        <li>
          <BaseCard tag="Handwerk" title="Holzprodukte" href="#handwerk" :icon="Hammer">
            <p>Aus der BBS&nbsp;II, verkauft in Kooperation an unseren Ständen.</p>
          </BaseCard>
        </li>
        <li>
          <BaseCard tag="Bite" title="Pizzaschnecken" href="#bite" :icon="Croissant">
            <p>Selbst gebacken, für zwischendurch am Stand.</p>
          </BaseCard>
        </li>
      </BaseCardGrid>
    </BaseSection>

    <!-- Print, with the recycling steps -->
    <BaseSection id="print" tone="cream" class="anchor">
      <BaseMediaText>
        <template #media>
          <BaseSlider :images="printImages" label="Schlüsselanhänger aus dem 3D-Drucker" ratio="1 / 1" />
        </template>

        <BaseHeading eyebrow="Print" title="Schlüsselanhänger aus dem 3D-Drucker">
          <p>
            Zum Beispiel Freundschaftsherzen zum Teilen. Wir drucken nur mit recyceltem Filament, also
            mit Kunststoff, der schon einmal benutzt wurde.
          </p>
        </BaseHeading>

        <div class="steps">
          <BaseHeading :level="3" title="So wird aus Resten neues Filament" />
          <ol class="steps__list">
            <li v-for="step in recyclingSteps" :key="step.title" class="steps__item">
              <strong>{{ step.title }}:</strong> {{ step.text }}
            </li>
          </ol>
        </div>

        <div class="print__links">
          <BaseButton
            variant="text"
            href="https://www.recyclingfabrik.com/"
            target="_blank"
            rel="noopener noreferrer"
            arrow
          >
            Recyclingfabrik Braunschweig (neues Fenster)
          </BaseButton>
          <p class="quiz-note">
            <BaseSticker>Bald hier</BaseSticker>
            <span>Unser Quiz zu Plastik im Wasser.</span>
          </p>
        </div>
      </BaseMediaText>
    </BaseSection>

    <!-- Handwerk -->
    <BaseSection id="handwerk" tone="light" class="anchor">
      <BaseMediaText reverse>
        <template #media>
          <BaseSlider :images="handwerkImages" label="Holzprodukte aus der BBS II" ratio="4 / 3" />
        </template>

        <BaseHeading eyebrow="Handwerk" title="Holzprodukte aus der BBS&nbsp;II">
          <p>
            Garderoben, Regale, Koffer und Tabletts fertigt die BBS&nbsp;II von Hand. Wir verkaufen sie
            in Kooperation an unseren Ständen.
          </p>
        </BaseHeading>
        <BaseSticker tone="cream" tilt="right">Kooperation mit der BBS&nbsp;II</BaseSticker>
      </BaseMediaText>
    </BaseSection>

    <!-- Bite: the one dark band of the page -->
    <BaseSection id="bite" tone="dark" class="anchor">
      <!-- Same media + text layout as Print and Handwerk, image left, so the three product
           sections alternate left / right / left -->
      <BaseMediaText>
        <template #media>
          <!-- BaseFrame inside media-text on purpose (user wish): the round frame suits the
               cut-out pizza snail better than a calm photo frame. Photo on white blends into
               the passe-partout. -->
          <div class="bite__media">
            <BaseFrame
              src="/images/artefakt/bite-pizzaschnecke.jpg"
              alt="Selbst gebackene Pizzaschnecke mit Käse und Schinken"
              plate="terracotta"
              label="Frisch & lecker"
              label-tone="blue"
              label-position="raised"
            />
            <!-- A little coarse salt: top left a single grain with a cluster just below it,
                 one cluster below the sticker and a single grain in the bottom right corner.
                 Terracotta, not cream: light specks on the dark band read as snow (user feedback) -->
            <BaseDecor kind="grain" class="bite__salt bite__salt--top-left" />
            <BaseDecor kind="salt" class="bite__salt bite__salt--left" />
            <BaseDecor kind="salt" class="bite__salt bite__salt--bottom-left" />
            <BaseDecor kind="grain" class="bite__salt bite__salt--bottom-right" />
          </div>
        </template>

        <!-- Placeholder copy: replace once the team has confirmed varieties and details -->
        <BaseHeading eyebrow="Bite" title="Pizzaschnecken und Brezeln" highlight="selbst gebacken." inverse>
          <p>
            Unsere Pizzaschnecken machen wir komplett selbst: Teig ausrollen, belegen, aufrollen und
            frisch backen. Es gibt sie in verschiedenen Sorten, zum Beispiel klassisch mit Käse und
            Schinken oder vegetarisch.
          </p>
        </BaseHeading>
        <p>
          Dazu verkaufen wir Brezeln. Was es gerade gibt, wechselt von Stand zu Stand, also lohnt
          sich das Vorbeischauen immer wieder.
        </p>
      </BaseMediaText>
    </BaseSection>

    <!-- Upcoming events as a list with large dates -->
    <BaseSection id="termine" tone="cream" class="anchor">
      <BaseSectionHead>
        <BaseHeading eyebrow="Termine" title="Hier steht unser Stand als Nächstes" />
        <template #action>
          <BaseButton variant="secondary" to="/termine" arrow>Alle Termine</BaseButton>
        </template>
      </BaseSectionHead>

      <BaseEventList :events="upcomingEvents" class="events">
        <template #empty>
          <p>Gerade stehen keine Termine fest. Neue Verkaufsstände findest du hier, sobald sie geplant sind.</p>
        </template>
      </BaseEventList>
    </BaseSection>

    <!-- About us (last section, so never dark) -->
    <BaseSection id="ueber-uns" tone="light" class="anchor">
      <BaseMediaText>
        <template #media>
          <BaseImage
            src="/images/artefakt/team-ha26b-gross.jpg"
            alt="Die Klasse HA26B, das Team hinter PRINT&BITE, auf einer Wiese unter Bäumen"
            ratio="4 / 3"
          />
        </template>

        <BaseHeading eyebrow="Über uns" title="Die Klasse HA26B führt PRINT&amp;BITE">
          <p>
            Wir sind die einjährige Berufsfachschule Wirtschaft mit Schwerpunkt Handel und IT an der
            BBS&nbsp;I Lüneburg. Wirtschaft lernen wir hier im eigenen Unternehmen.
          </p>
        </BaseHeading>
        <p class="about__text">
          3D-Druck, Backen, Verkauf und Marketing liegen komplett in unserer Hand. Dabei kalkulieren wir
          Produkte, planen Stände und übernehmen als Team Verantwortung.
        </p>
        <BaseButton variant="primary" to="/kontakt" arrow>Kontakt aufnehmen</BaseButton>
      </BaseMediaText>
    </BaseSection>
  </main>
</template>

<style scoped>
/* The header is sticky, so jump targets keep a gap below it */
.anchor {
  scroll-margin-top: calc(var(--space-xl) * 2);
}

/* Hero */
.hero {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  align-items: center;
  gap: var(--space-xl);
}

.hero__copy {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-lg);
}

.hero__actions {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-sm);
}

/* Bottom/right padding leaves room for the smaller frame overlapping the big one */
.hero__art {
  position: relative;
  isolation: isolate; /* the swirl behind the frames must not drop behind the section */
  width: 100%;
  max-width: 28rem;
  margin: 0 auto;
  padding: var(--space-md) var(--space-lg) var(--space-xl) 0;
}

.hero__frame-main {
  width: 74%;
}

.hero__frame-side {
  position: absolute;
  right: 0;
  bottom: 0;
  width: 42%;
}

/* Large swirl behind the frames (z-index -1), sized with the collage so it peeks out at the
   top right between the two frames at every width */
.hero__swirl {
  position: absolute;
  z-index: -1;
  top: 8%;
  right: calc(min(var(--space-lg), var(--container-padding)) * -1);
  width: 56%;
  height: auto;
  aspect-ratio: 1;
}

/* Stays inside the collage at every width, so it keeps clear of the headline */
.hero__sticker {
  position: absolute;
  top: var(--space-lg);
  left: 0;
}

@media (min-width: 64rem) {
  .hero {
    /* Text column exactly as wide as the headline (stays on two lines), the photo gets the rest */
    grid-template-columns: max-content minmax(0, 1fr);
    gap: var(--space-lg);
  }

  /* Photo ends exactly on the right content edge, like every other block */
  .hero__art {
    justify-self: end;
    max-width: 40rem;
    margin-right: 0;
  }

}

.areas,
.events {
  margin-top: var(--space-lg);
}

/* Print: recycling steps as a plain numbered list */
.steps {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
}

.steps__list {
  display: grid;
  gap: var(--space-xs);
  margin: 0;
  padding-left: var(--space-md);
}

.steps__item::marker {
  color: var(--color-blue);
  font-weight: var(--weight-bold);
}

.print__links {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-sm);
}

.quiz-note {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--space-sm); /* room for the sticker's offset shadow */
  font-size: var(--text-sm);
}

/* Bite: the circle fills most of the media column, so it weighs about as much as the
   photos in Print and Handwerk; the margin leaves room for the tilted plate and the salt */
.bite__media {
  position: relative;
  max-width: 26rem;
  margin: var(--space-md) auto;
}

/* Salt in the free corners next to the round frame, inside the media box so nothing
   leaves the screen on phones; never on the terracotta ring (same colour, grains there looked
   like bumps on the plate). The rotations only break up the identical shapes. */
.bite__salt {
  position: absolute;
}

.bite__salt--top-left {
  top: calc(var(--space-xs) * -1);
  left: 0;
  transform: rotate(-25deg);
}

/* Next to the top left grain, a little lower, still left of the ring */
.bite__salt--left {
  top: calc(var(--space-xl) - var(--space-sm));
  left: calc(min(var(--space-xl), var(--container-padding)) * -1);
  transform: rotate(-20deg);
}

.bite__salt--bottom-left {
  bottom: calc(var(--space-md) * -1);
  left: var(--space-sm);
  transform: rotate(150deg);
}

.bite__salt--bottom-right {
  right: calc(var(--space-sm) * -1);
  bottom: calc(var(--space-sm) * -1);
  transform: rotate(10deg);
}

/* Wide screens have room beside the column, so the outer salt moves further out */
@media (min-width: 64rem) {
  .bite__salt--left {
    top: var(--space-lg);
    left: calc(var(--space-lg) * -1); /* near the single grain, but clear of the ring */
  }

  .bite__salt--bottom-right {
    right: calc(var(--space-sm) * -1);
    bottom: calc(var(--space-sm) * -1);
  }
}

/* About us */
.about__text {
  max-width: 36rem;
}
</style>
