<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue'
import { Croissant, Hammer, Printer, type LucideIcon } from '@lucide/vue'
import {
  listPublicCategories,
  listPublicProducts,
  type PublicCategory,
  type PublicProduct,
} from '@/api/catalog'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseDecor from '@/components/base/BaseDecor.vue'
import BaseFrame from '@/components/base/BaseFrame.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import BaseShape from '@/components/base/BaseShape.vue'
import BaseSticker from '@/components/base/BaseSticker.vue'
import ProductCategorySection, {
  type CategoryDecoration,
} from '@/components/products/ProductCategorySection.vue'

// Product page (#23): one section per category with a card per product (each with an image slider).
// Everything comes from /admin/produkte; only the order and icons of the main areas below are fixed.

/** Icon (cards without photos) of the main areas, in the order they appear; other categories
 *  follow by name. Category descriptions come from the backend later. */
const AREAS: { name: string; icon: LucideIcon }[] = [
  {
    name: 'Print',
    icon: Printer,
  },
  {
    name: 'Bite',
    icon: Croissant,
  },
  {
    name: 'Handwerk',
    icon: Hammer,
  },
]

/** Decoration sets, in turn: every second category (the 2nd, 4th, ...) gets the next one, so
 *  decorated and plain sections alternate and the decorations don't repeat right away */
const DECORATIONS: CategoryDecoration[] = ['swirl', 'salt', 'mixed', 'crumbs']

function decorationOf(index: number): CategoryDecoration | undefined {
  if (index % 2 === 0) return undefined
  return DECORATIONS[((index - 1) / 2) % DECORATIONS.length]
}

/**
 * Grains of the hero collage, by their centre: x from the content's left edge (after the collage's
 * left padding) and y from the collage's bottom, both in % of its content width (cqw), so they keep their place in the two gaps between the frames: a group
 * above the pizza snail, left of the stand photo, and a smaller one right of the pizza snail,
 * under the stand photo.
 */
const HERO_GRAINS = [
  { x: 16, y: 65, scale: 1.3, turn: 15 },
  { x: 22.5, y: 66, scale: 0.8, turn: -30 },
  { x: 20, y: 59, scale: 0.8, turn: 40 },
  { x: 17.5, y: 54.5, scale: 1.1, turn: -10 },
  { x: 9.5, y: 52.5, scale: 0.9, turn: 60 },
  { x: 42, y: 9.5, scale: 1.1, turn: 25 },
  { x: 46.5, y: 6.5, scale: 0.9, turn: -45 },
  { x: 40, y: 5, scale: 1, turn: 10 },
  { x: 34, y: -1.5, scale: 0.9, turn: -20 },
]

const categories = ref<PublicCategory[]>([])
const products = ref<PublicProduct[]>([])
const loading = ref(true)
const loadError = ref('')

const orderedCategories = computed(() => {
  const rank = (category: PublicCategory) => {
    const index = AREAS.findIndex((area) => area.name === category.name)
    return index === -1 ? AREAS.length : index
  }
  // Array.sort is stable, so categories outside AREAS keep the API's name order
  return [...categories.value].sort((a, b) => rank(a) - rank(b))
})

const areaOf = (category: PublicCategory) => AREAS.find((area) => area.name === category.name)

const productsOf = (category: PublicCategory) =>
  products.value.filter((product) => product.categoryId === category.id)

/**
 * Anchor of a category section, from its name, e.g. "Kooperation & Handwerk" -> "kooperation-handwerk",
 * so links like /produkte#bite are readable and can be shared. Names are unique (the backend compares
 * them case-insensitively); a name without letters or digits falls back to the id.
 */
function anchorOf(category: PublicCategory): string {
  const slug = category.name
    .toLowerCase()
    .replace(/ä/g, 'ae')
    .replace(/ö/g, 'oe')
    .replace(/ü/g, 'ue')
    .replace(/ß/g, 'ss')
    .normalize('NFKD')
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
  return slug || `kategorie-${category.id}`
}

/** Jump links to every section, shown as an eyebrow row above each category heading */
const categoryIndex = computed(() =>
  orderedCategories.value.map((category) => ({ name: category.name, href: `#${anchorOf(category)}` })),
)

/** The sections only exist once loaded, so the browser can't jump to an anchor in the URL on its own */
async function scrollToUrlAnchor() {
  const id = decodeURIComponent(window.location.hash.slice(1))
  if (!id) return
  await nextTick()
  document.getElementById(id)?.scrollIntoView()
}

async function load() {
  loading.value = true
  loadError.value = ''
  try {
    const [loadedCategories, loadedProducts] = await Promise.all([
      listPublicCategories(),
      listPublicProducts(),
    ])
    categories.value = loadedCategories
    products.value = loadedProducts
    loading.value = false
    await scrollToUrlAnchor()
  } catch {
    loadError.value = 'Die Produkte können gerade nicht geladen werden. Bitte versuche es später noch einmal.'
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <main>
    <!-- Hero: the about page's collage mirrored and varied: photos left, text right (on phones
         text first). Big stand photo top right of the collage, the pizza snail overlapping its
         lower left; loose grains instead of the about page's swirl, so the two heroes don't look alike -->
    <BaseSection as="header" tone="cream">
      <div class="hero">
        <div class="hero__copy enter">
          <BaseHeading eyebrow="Unsere Produkte" title="Unsere Produkte." :level="1">
            <p>Alles, was wir in der Schülerfirma drucken, backen und bauen.</p>
          </BaseHeading>
          <!-- Like the front page hero: one primary (presses in on hover), one secondary -->
          <div class="hero__actions">
            <BaseButton variant="primary" to="/ueber-uns">Über die Schülerfirma</BaseButton>
            <BaseButton variant="secondary" to="/termine">Produkte direkt am Stand kaufen</BaseButton>
          </div>
        </div>

        <div class="hero__art enter enter--delay">
          <!-- White background shape like the front page hero: behind both frames, peeking out
               on the left between them (user 2026-12-16) -->
          <BaseShape variant="solid" color="white" class="hero__shape" />
          <!-- Web copy of assets/Verkauf/IMG_4935.jpeg, cropped square -->
          <BaseFrame
            src="/images/artefakt/produkte-stand.jpg"
            alt="Drei Schülerinnen und Schüler an unserem Verkaufsstand mit Gebäck, Schlüsselanhängern und Holzvögeln"
            plate="sage"
            tilt="right"
            class="hero__frame-main"
          />
          <!-- Stock photo (Pexels, Hert Niks, free licence) until we have our own; square crop around
               the plate, so the circle shows all the snails -->
          <BaseFrame
            src="/images/artefakt/produkte-pizzaschnecken.jpg"
            alt="Pizzaschnecken auf einem dunklen Teller"
            plate="terracotta"
            label="selbst gemacht"
            label-tone="blue"
            class="hero__frame-side"
          />
          <!-- Loose terracotta grains in the two gaps between the frames (positions in HERO_GRAINS) -->
          <BaseDecor
            v-for="(grain, index) in HERO_GRAINS"
            :key="index"
            kind="grain"
            size="sm"
            class="hero__grain"
            :style="{
              left: `calc(var(--space-lg) + ${grain.x}cqw)`,
              bottom: `${grain.y}cqw`,
              transform: `translate(-50%, 50%) scale(${grain.scale}) rotate(${grain.turn}deg)`,
            }"
          />
          <!-- Terracotta note and blue frame label: two stickers that clearly differ -->
          <BaseSticker tilt="left" class="hero__sticker">Mit Liebe</BaseSticker>
        </div>
      </div>
    </BaseSection>

    <BaseSection v-if="loading || loadError || orderedCategories.length === 0" tone="light">
      <p v-if="loading" role="status">Lade Produkte …</p>

      <div v-else-if="loadError" class="products__error">
        <BaseNotice tone="error">{{ loadError }}</BaseNotice>
        <BaseButton variant="secondary" size="sm" @click="load">Erneut versuchen</BaseButton>
      </div>

      <BaseNotice v-else>Hier erscheinen bald unsere Produkte.</BaseNotice>
    </BaseSection>

    <!-- Sections alternate light and cream (the header is cream); every cream one is decorated -->
    <template v-else>
      <ProductCategorySection
        v-for="(category, index) in orderedCategories"
        :id="anchorOf(category)"
        :key="category.id"
        :name="category.name"
        :products="productsOf(category)"
        :icon="areaOf(category)?.icon"
        :tone="index % 2 === 0 ? 'light' : 'cream'"
        :decoration="decorationOf(index)"
        :category-index="categoryIndex"
      />
    </template>
  </main>
</template>

<style scoped>
/* Hero: stacked on phones (text first), side by side from 64rem with the photos on the left */
.hero {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  align-items: center;
  gap: var(--space-xl);
}

.hero__actions {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-sm);
  margin-top: var(--space-md);
}

/* Room at the bottom/left for the small frame hanging off the big one, at the top for the sticker */
.hero__art {
  position: relative;
  width: 100%;
  max-width: 28rem;
  margin: 0 auto;
  padding: var(--space-lg) 0 var(--space-xl) var(--space-lg);
  container-type: inline-size; /* the grains are placed in cqw */
  isolation: isolate; /* the shape's z-index -1 stays inside the collage, above the cream */
}

/* Behind everything in the collage; cqw keeps it in the same place at every size */
.hero__shape {
  position: absolute;
  z-index: -1;
  top: 1cqw;
  left: -7cqw;
  width: 70cqw;
  height: 66cqw;
  transform: rotate(-15deg);
}

.hero__frame-main {
  width: 74%;
  margin-left: auto;
}

.hero__frame-side {
  position: absolute;
  bottom: 0;
  left: 0;
  width: 42%;
}

/* Grains placed by their centre in cqw of the collage, so they stay in the gaps at every size */
.hero__grain {
  position: absolute;
}

/* On the big frame's top edge at the right, inside the collage so it keeps clear of the text.
   translate, not transform: transform would replace the sticker's own tilt */
.hero__sticker {
  position: absolute;
  top: var(--space-lg);
  right: 0;
  translate: 0 -50%;
}

@media (min-width: 64rem) {
  .hero {
    grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
    gap: var(--space-lg);
  }

  /* Photos first, starting on the left content edge */
  .hero__art {
    order: -1;
    max-width: 36rem;
    margin-left: 0;
  }
}

.products__error {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-md);
}
</style>
