<script setup lang="ts">
/**
 * About page (/ueber-uns, issue #2): who runs PRINT&BITE, what we do, how we work and the
 * notice that we are a student company of BBS I (Lastenheft requirement 2).
 * Built only from design system blocks; sections alternate cream / light, the last one is
 * never dark (it would merge with the ink footer).
 *
 * Copy marked "PLACEHOLDER" is drafted from the front page and the Lastenheft and still has
 * to be confirmed by the team.
 */
import { Croissant, Hammer, Printer } from '@lucide/vue'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseDecor from '@/components/base/BaseDecor.vue'
import BaseFrame from '@/components/base/BaseFrame.vue'
import BaseFeatureList, { type FeatureItem } from '@/components/base/BaseFeatureList.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseImage from '@/components/base/BaseImage.vue'
import BaseInfoCard from '@/components/base/BaseInfoCard.vue'
import BaseMediaText from '@/components/base/BaseMediaText.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import BaseSectionHead from '@/components/base/BaseSectionHead.vue'
import BaseSticker from '@/components/base/BaseSticker.vue'

/** The three areas; the links jump to their sections further down this page */
const areas: FeatureItem[] = [
  {
    icon: Printer,
    title: 'Print',
    text: 'Schlüsselanhänger aus dem 3D-Drucker, gedruckt mit recyceltem Filament.',
    href: '#print',
    linkLabel: 'Mehr zu Print',
  },
  {
    icon: Croissant,
    title: 'Bite',
    text: 'Pizzaschnecken und Brezeln, liebevoll selbst gebacken.',
    href: '#bite',
    linkLabel: 'Mehr zu Bite',
  },
  {
    icon: Hammer,
    title: 'Handwerk',
    text: 'Holzprodukte der BBS II, die wir in Kooperation an unseren Ständen verkaufen.',
    href: '/#handwerk',
    linkLabel: 'Mehr zu Handwerk',
  },
]

/** How a keychain is made */
const printSteps = [
  { title: 'Entwerfen', text: 'Am Computer wird das Modell in einem 3D-Programm entworfen.' },
  { title: 'Drucken', text: 'Der 3D-Drucker baut es Schicht für Schicht aus recyceltem Filament auf.' },
  { title: 'Nacharbeiten', text: 'Wir entfernen Reste vom Druck und bringen Ring und Karabiner an.' },
  { title: 'Prüfen', text: 'Nur Anhänger, die gut halten und sauber aussehen kommen an den Stand.' },
]

/** How the pizza snails are made */
const bakingSteps = [
  { title: 'Teig', text: 'Wir bereiten den Teig vor und lassen ihn gehen.' },
  { title: 'Belegen', text: 'Ausrollen, belegen, zum Beispiel mit Käse und Schinken, und aufrollen.' },
  { title: 'Backen', text: 'In Scheiben geschnitten kommen die Schnecken frisch in den Ofen.' },
  { title: 'Verkaufen', text: 'Noch am selben Tag gibt es sie an unserem Stand.' },
]

/** What the class does itself */
const tasks = [
  { title: 'Planen', text: 'Wir suchen Termine aus, planen den Stand und teilen die Schichten ein.' },
  { title: 'Kalkulieren', text: 'Wir rechnen Material und Zeit durch und legen fest, was wir verkaufen.' },
  { title: 'Herstellen', text: 'Wir drucken die Anhänger nach Bedarf und backen am Verkaufstag frisch.' },
  { title: 'Verkaufen', text: 'Am Stand beraten wir, kassieren und werten danach aus, was gut lief.' },
]
</script>

<template>
  <main>
    <!-- Hero: text left, photo collage right (stacked on phones, text first) -->
    <BaseSection as="header" tone="cream">
      <div class="hero">
        <div class="hero__copy enter">
          <BaseHeading :level="1" eyebrow="Über uns" title="Wir sind" highlight="PRINT&amp;BITE">
            <p>
              Wir sind die Berufsfachschule Wirtschaft an der BBS&nbsp;I Lüneburg.
              <br>Wirtschaft lernen wir hier nicht nur im Unterricht, sondern praxisnah im eigenen Schülerunternehmen.
              Wir übernehmen die Planung, Herstellung und den Verkauf an unserem eigenen Ständen.
            </p>
          </BaseHeading>
        </div>

        <!-- Collage like the front page hero (same layout and accents): big round frame top left,
             smaller one overlapping its lower right, swirl behind both, sticker top left -->
        <div class="hero__art enter enter--delay">
          <!-- Team photo in the big circle: the round crop only cuts the trees at the sides, the whole
               class stays visible. The small one is a close-up of the products at our sales stand. -->
          <BaseFrame
            src="/images/artefakt/team-ha26b-gross.jpg"
            alt="Die Klasse HA26B, das Team hinter PRINT&BITE"
            plate="blue"
            class="hero__frame-main"
          />
          <BaseFrame
            src="/images/artefakt/verkauf-ente-anhaenger.jpg"
            alt="Unser Verkaufsstand: eine Holzente aus der BBS II mit bunten Schlüsselanhängern aus dem 3D-Drucker"
            plate="terracotta"
            tilt="right"
            label="Am Stand"
            label-tone="blue"
            class="hero__frame-side"
          />
          <!-- Big pizza snail swirl behind both frames, peeking out at the top right -->
          <BaseDecor kind="swirl" size="lg" class="hero__swirl" />
          <!-- Terracotta note and blue frame label: two stickers that clearly differ (as on the front page) -->
          <BaseSticker tilt="right" class="hero__sticker">Die HA26B</BaseSticker>
        </div>
      </div>
    </BaseSection>

    <!-- What we do: the three areas -->
    <BaseSection tone="light">
      <BaseHeading eyebrow="Was wir machen" title="Unsere Bereiche">
        <p>Alles, was wir herstellen oder anbieten, verkaufen wir an unseren Ständen in der Schule und auf Veranstaltungen.</p>
      </BaseHeading>
      <BaseFeatureList :items="areas" class="areas" />
    </BaseSection>

    <!-- How we work, with a photo from a sales stand -->
    <BaseSection tone="cream">
      <BaseMediaText reverse>
        <template #media>
          <div class="work__media">
            <BaseImage
              src="/images/artefakt/verkauf-stand.jpg"
              alt="Drei Schülerinnen und Schüler am Verkaufsstand von PRINT&BITE mit Holzprodukten, Schlüsselanhängern und Gebäck"
              ratio="4 / 3"
              frame="organic"
            />
            <!-- Blue: clear contrast on cream (terracotta looked pale there); the print swirl is
                 terracotta and the graffiti swirl sage -->
            <BaseDecor kind="swirl" color="blue" class="work__swirl" />
          </div>
        </template>

        <BaseHeading eyebrow="So arbeiten wir" title="Vom ersten Entwurf bis zur Kasse">
          <p>
            Herstellung, Verkauf und Marketing liegen komplett in unserer Hand. Dabei übernehmen wir
            als Team Verantwortung für jede Entscheidung.
          </p>
        </BaseHeading>

        <!-- PLACEHOLDER: tasks and wording to be confirmed by the team -->
        <ol class="steps">
          <li v-for="task in tasks" :key="task.title" class="steps__item">
            <strong>{{ task.title }}:</strong> {{ task.text }}
          </li>
        </ol>
      </BaseMediaText>
    </BaseSection>

    <!-- Print: how a keychain is made. The printer is a cut-out on white like the graffiti (the
         light section is white too, so it needs no frame); the printer's name as a sticker and
         a keychain made on it in a round frame, laid out like the hero collage -->
    <BaseSection id="print" tone="light">
      <BaseMediaText>
        <template #media>
          <div class="print__stage">
            <!-- Manufacturer product image of our printer model (Bambu Lab P1S Combo); the user
                 confirmed the rights on 2026-12-06. Replace with an own photo once one exists -->
            <BaseImage
              class="print__printer"
              src="/images/artefakt/print-3d-drucker.jpg"
              alt="Unser 3D-Drucker, ein Bambu Lab P1S, mit vier Filamentrollen in Weiß, Grün, Blau und Rot"
              ratio="5 / 7"
              frame="plain"
            />
            <!-- Printer name on the top edge at the left, over the filament box -->
            <BaseSticker tilt="left" class="print__sticker">Bambu Lab P1S</BaseSticker>
            <!-- One of our keychains in a round frame like in the hero collage, overlapping the
                 printer's lower right. Cut out on white and padded, so the circle never cuts it -->
            <BaseFrame
              src="/images/artefakt/print-anhaenger-lg.jpg"
              alt="Grauer Schlüsselanhänger aus dem 3D-Drucker mit Herz und den Buchstaben LG für Lüneburg"
              plate="terracotta"
              tilt="right"
              class="print__keychain"
            />
          </div>
        </template>

        <BaseHeading eyebrow="Print" title="So entsteht ein Anhänger">
          <p>Unsere Schlüsselanhänger drucken wir selbst, vom ersten Entwurf bis zum fertigen Stück.</p>
        </BaseHeading>

        <ol class="steps">
          <li v-for="step in printSteps" :key="step.title" class="steps__item">
            <strong>{{ step.title }}:</strong> {{ step.text }}
          </li>
        </ol>

        <!-- Standalone text link, so it gets the curl arrow (styleguide rule); external like the
             footer links, so it opens in a new tab -->
        <BaseButton
          variant="text"
          curl
          href="https://www.recyclingfabrik.com/"
          target="_blank"
          rel="noopener noreferrer"
        >
          Recyclingfabrik Braunschweig
        </BaseButton>
      </BaseMediaText>
    </BaseSection>

    <!-- Bite: the one dark band of the page (never the last section) -->
    <BaseSection id="bite" tone="dark">
      <BaseMediaText reverse>
        <template #media>
          <div class="bite__media">
            <!-- PLACEHOLDER image: photo from baking follows (portrait, 3 / 4) -->
            <BaseImage alt="Platzhalter: Foto vom Backen folgt" frame="organic" ratio="3 / 4" />
            <!-- Coarse salt in terracotta, not cream: light specks on the dark band read as snow
                 (user feedback on the front page Bite band); at the free corners -->
            <BaseDecor kind="salt" class="bite__salt bite__salt--top" />
            <BaseDecor kind="grain" size="sm" class="bite__salt bite__salt--grain" />
            <BaseDecor kind="salt" class="bite__salt bite__salt--bottom" />
          </div>
        </template>

        <BaseHeading eyebrow="Bite" title="Frisch gebacken" highlight="von uns." inverse>
          <p>Unsere Pizzaschnecken backen wir selbst, und zwar am Verkaufstag.</p>
        </BaseHeading>

        <ol class="steps">
          <li v-for="step in bakingSteps" :key="step.title" class="steps__item">
            <strong>{{ step.title }}:</strong> {{ step.text }}
          </li>
        </ol>

        <BaseSticker tone="cream" tilt="left">Jeden Verkaufstag frisch</BaseSticker>
      </BaseMediaText>
    </BaseSection>

    <!-- Spotlight on the graffiti lettering: the cut-out large on white (the light section is
         white too, so it needs no frame) next to its story; no accents, the lettering is the focus -->
    <BaseSection tone="light">
      <BaseMediaText>
        <template #media>
          <BaseImage
            src="/images/artefakt/graffiti-schriftzug.jpg"
            alt="Schriftzug PRINT&BITE als orangefarbenes Graffiti, von Hand mit Marker gezeichnet"
            ratio="9 / 10"
            frame="plain"
          />
        </template>

        <BaseHeading eyebrow="Selbst gestaltet" title="Vom Stand-Schild auf die Webseite">
          <!-- PLACEHOLDER: name the artist only with their consent -->
          <p>
            Unseren Schriftzug hat jemand aus der Klasse von Hand mit Marker auf das Schild an unserem
            Stand gezeichnet. Er gefiel uns so gut, dass er jetzt auch hier zu sehen ist.
          </p>
        </BaseHeading>
      </BaseMediaText>
    </BaseSection>

    <!-- Key facts and the student company notice (Lastenheft requirement 2) -->
    <BaseSection tone="cream">
      <BaseHeading eyebrow="Auf einen Blick" title="Ein Schülerunternehmen der BBS&nbsp;I">
        <!-- PLACEHOLDER: legal wording to be checked with the school (see Impressum, issue #8) -->
        <p>
          PRINT&amp;BITE ist ein Schülerunternehmen der BBS&nbsp;I Lüneburg. Wir arbeiten im Rahmen des
          Unterrichts und werden dabei von unseren Lehrkräften begleitet.
        </p>
      </BaseHeading>

      <!-- One key fact per area (styleguide rule for BaseInfoCard); school and class are in the text above -->
      <div class="facts">
        <BaseInfoCard label="Kooperation" :icon="Hammer">
          BBS&nbsp;II
          <template #detail>Die Holzprodukte an unseren Ständen kommen aus der BBS&nbsp;II.</template>
        </BaseInfoCard>
        <!-- Small sage salt centred on the card's top right corner (empty padding there) -->
        <BaseDecor kind="salt" color="sage" size="sm" class="facts__salt" />
      </div>
    </BaseSection>

    <!-- Call to action; light, since the last section is never dark -->
    <BaseSection tone="light">
      <BaseSectionHead>
        <BaseHeading eyebrow="Vorbeischauen" title="Komm an unseren Stand">
          <p>Am Stand erzählen wir dir gern mehr. Oder schreib uns einfach.</p>
        </BaseHeading>
        <template #action>
          <div class="cta__actions">
            <BaseButton variant="primary" to="/termine">Nächsten Stand finden</BaseButton>
            <BaseButton variant="secondary" to="/kontakt">Kontakt aufnehmen</BaseButton>
          </div>
        </template>
      </BaseSectionHead>
    </BaseSection>
  </main>
</template>

<style scoped>
/* Hero: same layout as the front page hero */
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
.facts {
  margin-top: var(--space-lg);
}

/* Step lists (print, baking, how we work): plain numbered list like the recycling steps on
   the front page */
.steps {
  display: grid;
  gap: var(--space-xs);
  margin: 0;
  padding-left: var(--space-md);
}

.steps__item::marker {
  color: var(--color-highlight); /* blue on light sections, terracotta on the dark band */
  font-weight: var(--weight-bold);
}

/* How we work: swirl on the photo's top right */
.work__media {
  position: relative;
}

/* Phones: centred on the top edge, flush with the right corner (half the swirl beside the
   corner would leave the narrow page gutter); from 64rem centred exactly on the corner */
.work__swirl {
  position: absolute;
  top: 0;
  right: 0;
  translate: 0 -50%;
}

@media (min-width: 64rem) {
  .work__swirl {
    translate: 50% -50%;
  }
}

/* Print: collage like the hero. The printer is the main image on the left, the round keychain
   frame overlaps its lower right; the bottom padding is the room the frame hangs below it */
.print__stage {
  position: relative;
  isolation: isolate;
  width: 100%;
  max-width: 28rem;
  margin: 0 auto;
  padding: var(--space-md) 0 var(--space-xl);
}

.print__printer {
  width: 62%;
}

/* Printer name centred on the printer's top edge, at the left over the filament box.
   translate, not transform: transform would replace the sticker's own tilt */
.print__sticker {
  position: absolute;
  top: var(--space-md);
  left: 0;
  translate: 0 -50%;
}

.print__keychain {
  position: absolute;
  right: 0;
  bottom: 0;
  width: 52%;
}

/* Fact card with the salt on its corner; as wide as the card */
.facts {
  position: relative;
  width: fit-content;
  max-width: 100%;
}

.facts__salt {
  position: absolute;
  top: 0;
  right: 0;
  transform: translate(50%, -50%) rotate(15deg);
}

/* Bite: the padding is the room around the photo for the salt, so nothing leaves the screen
   on phones; the photo's corners sit at (padding, padding) */
.bite__media {
  position: relative;
  max-width: 26rem;
  margin: 0 auto;
  padding: var(--space-md);
}

.bite__salt {
  position: absolute;
}

/* Centred on a point a little outside the top left corner, so the grains keep clear of the
   photo's edge */
.bite__salt--top {
  top: calc(var(--space-md) - var(--space-sm));
  left: calc(var(--space-md) - var(--space-sm));
  transform: translate(-50%, -50%) rotate(-20deg);
}

/* A single grain loosely beside the cluster, fully left of the photo */
.bite__salt--grain {
  top: calc(var(--space-md) + var(--space-xl));
  left: calc(var(--space-md) - var(--space-xs));
  transform: translateX(-100%);
}

/* Same distance outside the bottom right corner */
.bite__salt--bottom {
  right: calc(var(--space-md) - var(--space-sm));
  bottom: calc(var(--space-md) - var(--space-sm));
  transform: translate(50%, 50%) rotate(150deg);
}

.cta__actions {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-sm);
}
</style>
