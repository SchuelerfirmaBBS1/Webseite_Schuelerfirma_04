<script setup lang="ts">
import { computed, ref, useId } from 'vue'
import { Package, type LucideIcon } from '@lucide/vue'
import type { PublicProduct } from '@/api/catalog'
import BaseCard from '@/components/base/BaseCard.vue'
import BaseCardGrid from '@/components/base/BaseCardGrid.vue'
import BaseDecor from '@/components/base/BaseDecor.vue'
import BaseExpandButton from '@/components/base/BaseExpandButton.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseModal from '@/components/base/BaseModal.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import BaseSlider, { type SliderImage } from '@/components/base/BaseSlider.vue'
import { formatPrice } from '@/utils/price'

/**
 * Decoration set of a category section (playful accents from the styleguide). The set sits fully
 * visible at the right end of the heading row, flush with the card grid's right edge; that spot is
 * free at every width, so it never touches the heading text, cards or buttons:
 * - swirl: a blue swirl
 * - salt: a sage salt cluster with a loose terracotta grain
 * - mixed: a small sage swirl next to a terracotta salt cluster and a grain
 * Colours are chosen for cream sections (the page decorates every second, cream section);
 * terracotta lines look pale on cream, so the swirls are blue and sage.
 */
export type CategoryDecoration = 'swirl' | 'salt' | 'mixed'

/**
 * One category of the product page: heading and intro, then one card per product. Each card
 * has a slider with all images of the product (main image first) and the product's text.
 * A product without images gets the card's icon area instead (cream with the category's icon).
 * Sliders use 4 / 3 like that icon area, so cards with and without photos line up.
 * Collapsed, two rows are shown: 2 cards while the grid has one column, 6 once it has three
 * (BaseCardGrid switches at 48rem of its own width); a chevron below shows the rest.
 * A click on an image opens that product's images enlarged in a modal (whole photos, starting at
 * the clicked one). Only that product: for another one, close it and click there.
 */
const props = withDefaults(
  defineProps<{
    name: string
    products: PublicProduct[]
    eyebrow?: string
    /** Lead text under the heading; for the category description once the backend has one */
    intro?: string
    tone?: 'light' | 'cream'
    /** Shown on cards of products without images */
    icon?: LucideIcon
    /** Decoration set; none if left out */
    decoration?: CategoryDecoration
    /** Jump links to all categories of the page, shown like an eyebrow above the heading; the entry
     *  with this section's name is marked as the current one instead of being a link */
    categoryIndex?: { name: string; href: string }[]
  }>(),
  { tone: 'light', icon: () => Package },
)

/** Cards in two rows: one column on narrow grids, three on wide ones */
const ROWS_NARROW = 2
const ROWS_WIDE = 6

const listId = useId()
const expanded = ref(false)

/** The product shown enlarged and the image to start with */
const enlarged = ref<{ product: PublicProduct; start: number } | null>(null)
const lightboxOpen = ref(false)

function enlarge(product: PublicProduct, start: number) {
  enlarged.value = { product, start }
  lightboxOpen.value = true
}

/** Main image first, the others in the order the team set */
function slidesOf(product: PublicProduct): SliderImage[] {
  return [...product.images]
    .sort((a, b) => Number(b.isPrimary) - Number(a.isPrimary))
    .map((image) => ({ src: image.url, alt: image.description || product.name }))
}

/** The toggle is needed at all, and on wide grids too (else only on narrow ones) */
const collapsible = computed(() => props.products.length > ROWS_NARROW)
const collapsibleWide = computed(() => props.products.length > ROWS_WIDE)
const toggleLabel = computed(() =>
  expanded.value ? 'Weniger Produkte zeigen' : `Alle ${props.products.length} Produkte zeigen`,
)
</script>

<template>
  <BaseSection :tone="tone" class="category">
    <!-- Eyebrow-style index: all categories, the current one with the eyebrow's terracotta dash -->
    <nav v-if="categoryIndex && categoryIndex.length > 1" class="category__index" :aria-label="`Kategorien (hier: ${name})`">
      <ul>
        <li v-for="entry in categoryIndex" :key="entry.href">
          <span v-if="entry.name === name" class="category__index-item category__index-item--current" aria-current="location">
            {{ entry.name }}
          </span>
          <a v-else :href="entry.href" class="category__index-item tap-target">{{ entry.name }}</a>
        </li>
      </ul>
    </nav>

    <div class="category__head">
      <BaseHeading :eyebrow="eyebrow" :title="name">
        <!-- Conditional slot: without intro BaseHeading renders no empty lead block -->
        <template v-if="intro" #default>
          <p>{{ intro }}</p>
        </template>
      </BaseHeading>

      <div v-if="decoration" class="decor">
        <BaseDecor v-if="decoration === 'swirl'" kind="swirl" color="blue" class="decor__swirl" />
        <template v-else-if="decoration === 'salt'">
          <BaseDecor kind="grain" size="sm" class="decor__grain" />
          <BaseDecor kind="salt" color="sage" class="decor__salt" />
        </template>
        <template v-else>
          <BaseDecor kind="swirl" size="sm" color="sage" class="decor__swirl decor__swirl--small" />
          <BaseDecor kind="salt" class="decor__salt" />
          <BaseDecor kind="grain" size="sm" color="sage" class="decor__grain" />
        </template>
      </div>
    </div>

    <template v-if="products.length > 0">
      <div :id="listId" class="category__products" :class="{ 'category__products--collapsed': !expanded }">
        <BaseCardGrid as="ul" :columns="3">
          <li v-for="product in products" :key="product.id">
            <BaseCard :title="product.name" :icon="icon">
              <template v-if="product.images.length > 0" #media>
                <BaseSlider
                  :images="slidesOf(product)"
                  :label="`Bilder: ${product.name}`"
                  ratio="4 / 3"
                  frame="plain"
                  zoomable
                  @open="enlarge(product, $event)"
                />
              </template>
              <p v-if="product.description" class="product__description">{{ product.description }}</p>
              <p v-if="product.price !== null" class="product__price">{{ formatPrice(product.price) }}</p>
            </BaseCard>
          </li>
        </BaseCardGrid>
      </div>

      <div
        v-if="collapsible"
        class="category__toggle"
        :class="{ 'category__toggle--narrow-only': !collapsibleWide }"
      >
        <BaseExpandButton v-model:expanded="expanded" :label="toggleLabel" :controls="listId" />
      </div>
    </template>

    <p v-else class="category__soon">Hier kommen bald Produkte dazu.</p>

    <BaseModal v-model:open="lightboxOpen" size="lg" :title="enlarged?.product.name ?? ''">
      <!-- Mounted per opening, so it starts at the clicked image -->
      <BaseSlider
        v-if="lightboxOpen && enlarged"
        :images="slidesOf(enlarged.product)"
        :label="`Bilder: ${enlarged.product.name}`"
        :start="enlarged.start"
        ratio="4 / 3"
        fit="contain"
        frame="plain"
        arrows="outside"
      />
    </BaseModal>
  </BaseSection>
</template>

<style scoped>
/* Index row: same type as BaseHeading's eyebrow (bold uppercase label), wrapping on phones */
.category__index {
  margin-bottom: var(--space-sm);
}

.category__index ul {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--space-xs) var(--space-md);
  margin: 0;
  padding: 0;
  list-style: none;
}

/* Each entry is its own flex line box, so the current one (with its dash) lines up with the links */
.category__index li {
  display: flex;
}

.category__index-item {
  display: inline-flex;
  line-height: 1;
  align-items: center;
  gap: var(--space-xs);
  color: var(--color-ink);
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
  text-decoration: none;
  text-transform: uppercase;
}

/* The current category carries the eyebrow's terracotta dash */
.category__index-item--current::before {
  width: 1.5rem;
  height: 2px;
  background: var(--color-terracotta);
  content: '';
}

@media (hover: hover) {
  a.category__index-item:hover {
    text-decoration: underline;
    text-decoration-color: var(--color-terracotta);
    text-decoration-thickness: 2px;
    text-underline-offset: 0.3em;
  }
}

/* Heading left, decoration right, centred on each other; the heading may wrap, the decoration
   keeps its size */
.category__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-md);
}

.category__head > :first-child {
  min-width: 0;
}

/* Decoration group: one row, aligned to the bottom so the grains sit low beside the clusters */
.decor {
  display: flex;
  flex-shrink: 0;
  align-items: flex-end;
  gap: var(--space-xs);
}

.decor__swirl {
  rotate: 20deg;
}

.decor__salt {
  rotate: -15deg;
}

/* The loose grain sits a little apart and higher, so the group doesn't look tidy */
.decor__grain {
  margin-bottom: var(--space-sm);
  rotate: 30deg;
}

/* Mixed set: the small swirl rides higher than the cluster */
.decor__swirl--small {
  align-self: flex-start;
}

.category__products,
.category__soon {
  margin-top: var(--space-lg);
}

/* Same width as the grid inside, so these queries switch together with its columns */
.category__products,
.category__toggle {
  container-type: inline-size;
}

/* Collapsed: two rows. Mobile first: 2 cards in one column, 6 from three columns on */
.category__products--collapsed :deep(.base-card-grid__grid > li:nth-child(n + 3)) {
  display: none;
}

@container (min-width: 48rem) {
  .category__products--collapsed :deep(.base-card-grid__grid > li:nth-child(n + 3):nth-child(-n + 6)) {
    display: flex;
  }
}

.category__toggle {
  display: flex;
  justify-content: center;
  margin-top: var(--space-lg);
}

/* 3 to 6 products all fit in two rows of three: the toggle is only needed on narrow grids */
@container (min-width: 48rem) {
  .category__toggle--narrow-only > * {
    display: none;
  }
}

/* Keeps the team's line breaks from the admin textarea */
.product__description {
  white-space: pre-line;
}

/* Bottom of the card, so prices line up across a row */
.product__price {
  margin-top: auto;
  padding-top: var(--space-xs);
  color: var(--color-blue);
  font-size: var(--text-lg);
  font-weight: var(--weight-bold);
}
</style>
