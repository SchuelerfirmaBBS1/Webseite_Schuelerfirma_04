<script setup lang="ts">
/**
 * Front page, built only from the design system (tokens + Base components).
 * Sections: hero, products, sustainability (with quiz teaser), upcoming events, about us.
 */
import { computed } from 'vue'
import { CalendarDays } from '@lucide/vue'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseCard from '@/components/base/BaseCard.vue'
import BaseCardGrid from '@/components/base/BaseCardGrid.vue'
import BaseDecor from '@/components/base/BaseDecor.vue'
import BaseFrame from '@/components/base/BaseFrame.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseImage from '@/components/base/BaseImage.vue'
import BaseInfoCard from '@/components/base/BaseInfoCard.vue'
import BaseMediaText from '@/components/base/BaseMediaText.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import BaseSectionHead from '@/components/base/BaseSectionHead.vue'
import BaseEventList from '@/components/base/BaseEventList.vue'
import BaseSticker from '@/components/base/BaseSticker.vue'
import BaseTag from '@/components/base/BaseTag.vue'
import { events } from '@/data/events'
import { getUpcomingEvents } from '@/utils/upcomingEvents'

/** The next three events; the date is read once when the page is set up */
const upcomingEvents = computed(() => getUpcomingEvents(events, new Date()))

const nextEvent = computed(() => upcomingEvents.value[0])

const recyclingSteps = [
  {
    step: 'Schritt 1',
    title: 'Reste sammeln',
    text: 'Fehldrucke und andere Kunststoffreste aus dem 3D-Druck werden gesammelt.',
  },
  {
    step: 'Schritt 2',
    title: 'Zu Granulat aufbereiten',
    text: 'Das Material wird sortiert und zerkleinert, damit es weiterverarbeitet werden kann.',
  },
  {
    step: 'Schritt 3',
    title: 'Neues Filament drucken',
    text: 'Aus dem Granulat entsteht neues Filament, und daraus drucken wir unsere Produkte.',
  },
]
</script>

<template>
  <main class="home">
    <!-- Hero -->
    <BaseSection as="header" tone="cream" class="hero">
      <div class="hero__grid">
        <div class="hero__copy enter">
          <BaseHeading
            :level="1"
            eyebrow="Schülerunternehmen der BBS&nbsp;I Lüneburg"
            title="3D-Druck, Holz und Snacks"
            highlight="aus der Klasse HA26B."
          >
            <p>
              Bei PRINT&amp;BITE drucken wir Schlüsselanhänger aus recyceltem Filament, verkaufen
              Holzprodukte aus der BBS&nbsp;II und backen Pizzaschnecken. Alles gibt es an unseren
              Verkaufsständen.
            </p>
          </BaseHeading>

          <BaseInfoCard v-if="nextEvent" as="p" label="Nächster Stand" :icon="CalendarDays">
            <time :datetime="nextEvent.iso">{{ nextEvent.label }}</time>
            <template #detail>{{ nextEvent.name }}</template>
          </BaseInfoCard>

          <div class="hero__actions">
            <BaseButton variant="primary" href="#produkte" arrow>Produkte ansehen</BaseButton>
            <BaseButton variant="secondary" to="/termine">Termine ansehen</BaseButton>
          </div>
        </div>

        <div class="hero__art enter enter--delay">
          <BaseFrame
            src="/images/artefakt/print-anhaenger-zusammengesteckt.jpg"
            alt="Herz-Schlüsselanhänger aus dem 3D-Drucker, zwei Hälften zusammengesteckt"
            plate="blue"
            label="Print"
            label-tone="terracotta"
            class="hero__frame-main"
          />
          <BaseFrame
            src="/images/artefakt/handwerk-uebersicht-hoch.jpg"
            alt="Holzprodukte der BBS II: Garderobe in Pinguinform, Regale und ein Tablett"
            plate="terracotta"
            tilt="right"
            class="hero__frame-side"
          />
          <BaseDecor kind="star" spin class="hero__star" />
          <BaseSticker tilt="right" class="hero__sticker">Aus recyceltem Filament</BaseSticker>
        </div>
      </div>
    </BaseSection>

    <!-- Products -->
    <BaseSection id="produkte" tone="light">
      <BaseHeading eyebrow="Produkte" title="Gedruckt, gebaut" highlight="und frisch gebacken.">
        <p>
          PRINT&amp;BITE hat drei Bereiche: 3D-Druck, Handwerk aus Holz und Snacks. Kaufen kannst du
          alles an unseren Verkaufsständen in der Schule und auf Veranstaltungen.
        </p>
      </BaseHeading>

      <BaseCardGrid :columns="2" class="products">
        <BaseCard tag="Print" title="Schlüsselanhänger aus dem 3D-Drucker">
          <template #media>
            <BaseImage
              src="/images/artefakt/print-herz-anhaenger.jpg"
              alt="Roter Herz-Schlüsselanhänger aus dem 3D-Drucker"
              ratio="4 / 3"
            />
          </template>
          <p>
            Zum Beispiel Freundschaftsherzen zum Teilen. Gedruckt wird nur mit recyceltem Filament.
          </p>
        </BaseCard>

        <BaseCard tag="Handwerk" title="Holzprodukte aus der BBS&nbsp;II">
          <template #media>
            <BaseImage
              src="/images/artefakt/handwerk-uebersicht.jpg"
              alt="Holzprodukte der BBS II vor einer weißen Wand"
              ratio="4 / 3"
            />
          </template>
          <p>Handgefertigt von der BBS&nbsp;II. Wir verkaufen sie in Kooperation an unseren Ständen.</p>
        </BaseCard>

        <BaseCard tag="Bite" title="Pizzaschnecken und Brezeln" class="products__bite">
          <p>Die Pizzaschnecken backen wir selbst, dazu gibt es Brezeln für zwischendurch.</p>
        </BaseCard>
      </BaseCardGrid>
    </BaseSection>

    <!-- Sustainability -->
    <BaseSection id="nachhaltigkeit" tone="cream">
      <BaseHeading
        eyebrow="Nachhaltigkeit"
        title="Recyceltes Filament"
        highlight="für jeden Druck."
      >
        <p>
          Unsere Print-Produkte entstehen aus Kunststoff, der schon einmal benutzt wurde. Wie aus
          Resten neues Filament wird, zeigt zum Beispiel die Recyclingfabrik in Braunschweig.
        </p>
      </BaseHeading>

      <BaseCardGrid as="ol" class="steps">
        <li v-for="item in recyclingSteps" :key="item.step">
          <BaseCard :tag="item.step" :title="item.title">
            <p>{{ item.text }}</p>
          </BaseCard>
        </li>
      </BaseCardGrid>

      <div class="sustainability__footer">
        <BaseButton
          variant="text"
          href="https://www.recyclingfabrik.com/"
          target="_blank"
          rel="noopener noreferrer"
          arrow
        >
          Recyclingfabrik ansehen
        </BaseButton>

        <p class="quiz-note">
          <BaseTag tone="terracotta">Bald hier</BaseTag>
          <span>Unser Quiz zu Plastik im Wasser: Teste, wie gut du dich auskennst.</span>
        </p>
      </div>
    </BaseSection>

    <!-- Upcoming events -->
    <BaseSection id="termine" tone="dark">
      <BaseSectionHead>
        <BaseHeading eyebrow="Termine" title="Unsere nächsten Verkaufsstände" inverse>
          <p>Hier triffst du PRINT&amp;BITE als Nächstes, mit allen drei Bereichen.</p>
        </BaseHeading>
        <template #action>
          <BaseButton variant="accent" to="/termine" arrow>Alle Termine ansehen</BaseButton>
        </template>
      </BaseSectionHead>

      <BaseEventList :events="upcomingEvents" class="events">
        <template #empty>
          <p>Gerade stehen keine Termine fest. Neue Verkaufsstände findest du hier, sobald sie geplant sind.</p>
        </template>
      </BaseEventList>
    </BaseSection>

    <!-- About us (never dark: it is the last section before the footer) -->
    <BaseSection id="ueber-uns" tone="light">
      <BaseMediaText>
        <template #media>
          <BaseImage
            src="/images/artefakt/team-ha26b.jpg"
            alt="Die Klasse HA26B, das Team hinter PRINT&BITE, auf einer Wiese unter Bäumen"
            ratio="4 / 3"
          />
        </template>

        <BaseHeading eyebrow="Über uns" title="Die Klasse HA26B" highlight="führt PRINT&amp;BITE.">
          <p>
            Wir sind die einjährige Berufsfachschule Wirtschaft mit Schwerpunkt Handel und IT an der
            BBS&nbsp;I Lüneburg. Wirtschaft lernen wir hier im eigenen Unternehmen: 3D-Druck, Backen,
            Verkauf und Marketing liegen komplett in unserer Hand.
          </p>
        </BaseHeading>

        <p>
          Dabei kalkulieren wir Produkte, planen Verkaufsstände und übernehmen als Team echte
          Verantwortung. Probiert unsere Produkte, wir freuen uns auf euch.
        </p>

        <BaseButton variant="primary" to="/kontakt" arrow>Kontakt aufnehmen</BaseButton>
      </BaseMediaText>
    </BaseSection>
  </main>
</template>

<style scoped>
/* Hero: copy and collage stacked on phones, side by side from desktop */
.hero__grid {
  display: grid;
  grid-template-columns: 1fr;
  align-items: center;
  gap: var(--space-xl);
}

.hero__copy {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-md);
}

.hero__actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--space-sm);
}

/* Collage: large round frame top left, smaller round frame overlapping its lower right */
.hero__art {
  position: relative;
  width: 100%;
  max-width: 26rem;
  margin: 0 auto;
  padding: var(--space-md) var(--space-lg) var(--space-xl) 0;
}

.hero__frame-main {
  width: 72%;
}

.hero__frame-side {
  position: absolute;
  right: 0;
  bottom: 0;
  width: 44%;
}

.hero__star {
  position: absolute;
  top: 0;
  right: var(--space-md);
}

/* Inside the collage on phones; sticks out to the left once there is room */
.hero__sticker {
  position: absolute;
  top: var(--space-lg);
  left: 0;
}

@media (min-width: 64rem) {
  .hero__grid {
    grid-template-columns: 1.1fr 1fr;
  }

  .hero__art {
    margin-right: 0;
  }

  .hero__sticker {
    left: calc(var(--space-sm) * -1);
  }
}

.products,
.steps,
.events {
  margin-top: var(--space-lg);
}

/* Bite spans the whole row below the two photo cards */
.products__bite {
  grid-column: 1 / -1;
}

/* Sustainability */
.sustainability__footer {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-md);
  margin-top: var(--space-lg);
}

.quiz-note {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--space-xs);
  font-size: var(--text-sm);
}

@media (min-width: 48rem) {
  .sustainability__footer {
    flex-direction: row;
    align-items: center;
    justify-content: space-between;
  }
}
</style>
