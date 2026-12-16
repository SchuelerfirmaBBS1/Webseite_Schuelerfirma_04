<script setup lang="ts">
import { computed, ref, useId } from 'vue'
import { Package, type LucideIcon } from '@lucide/vue'
import type { PublicProduct } from '@/api/catalog'
import BaseCard from '@/components/base/BaseCard.vue'
import BaseCardGrid from '@/components/base/BaseCardGrid.vue'
import BaseDecor from '@/components/base/BaseDecor.vue'
import BaseExpandButton from '@/components/base/BaseExpandButton.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseLightbox, { type LightboxImage } from '@/components/base/BaseLightbox.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import BaseSlider, { type SliderImage } from '@/components/base/BaseSlider.vue'
import { formatPrice } from '@/utils/price'

/**
 * Decoration set of a category section (playful accents from the styleguide). The set sits fully
 * visible at the right end of the heading row, flush with the card grid's right edge; that spot is
 * free at every width, so it never touches the heading text, cards or buttons:
 * - swirl: a blue swirl; on wide screens (96rem) instead three swirls in the page margins beside
 *   the content: a big one on the left page edge at the top, a small one below it in the left
 *   margin, a big one at the bottom right
 * - salt: a terracotta salt cluster with a loose grain; on wide screens (96rem) instead loose
 *   terracotta grains in the margins: a group left of the heading, one at the cards' bottom right corner
 * - mixed: a small sage swirl next to a terracotta salt cluster and a grain; on wide screens (96rem)
 *   instead the swirl set mirrored in sage: a bigger swirl at the top right, a small one in the
 *   right margin, a big one cut off by the left page edge at the bottom
 * - crumbs: the salt set mirrored: on wide screens the cluster and grains in the right margin beside
 *   the heading and at the cards' bottom left corner; below 96rem the same cluster as the salt set
 * Colours are chosen for cream sections (the page decorates every second, cream section);
 * terracotta lines look pale on cream, so the swirls are blue and sage.
 */
export type CategoryDecoration = 'swirl' | 'salt' | 'mixed' | 'crumbs'

/**
 * One category of the product page: heading and intro, then one card per product. Each card
 * has a slider with all images of the product (main image first) and the product's text.
 * A product without images gets the card's icon area instead (cream with the category's icon).
 * Sliders use 4 / 3 like that icon area, so cards with and without photos line up.
 * Collapsed, only the first row is shown: 1 card while the grid has one column, 3 once it has
 * three (BaseCardGrid switches at 48rem of its own width); a chevron below shows the rest.
 * A click on an image opens that product's images enlarged in a lightbox (whole photos, starting at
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

/** Cards in the first row: one column on narrow grids, three on wide ones */
const FIRST_ROW_NARROW = 1
const FIRST_ROW_WIDE = 3

/** A loose grain (or a salt cluster) in the page margin: centre offset in rem, size factor and turn */
interface MarginGrain {
  x: number
  y: number
  scale: number
  turn: number
  /** A salt cluster (md, unscaled looks best) instead of a single grain */
  cluster?: boolean
}

/** Salt set, left of the heading: a cluster with two loose grains, x to the left of the content
 *  edge, y down from the section's content top (the eyebrow index) */
const SALT_HEAD_GRAINS: MarginGrain[] = [
  { x: 3.4, y: 7.4, scale: 1, turn: -20, cluster: true },
  { x: 3.6, y: 2.8, scale: 1, turn: 15 },
  { x: 0.6, y: 5.9, scale: 0.8, turn: 60 },
]

/** Salt set, at the cards' bottom right corner: x to the right of the grid, y from its bottom
 *  (negative: above it), so they follow the grid when it is expanded */
const SALT_CORNER_GRAINS: MarginGrain[] = [
  { x: 2.1, y: -5.9, scale: 1, turn: 20 },
  { x: 4.6, y: -3.25, scale: 0.9, turn: -30 },
  { x: 4.25, y: -0.1, scale: 1, turn: 80 },
  { x: 0.25, y: 1, scale: 1.1, turn: -10 },
  { x: 1.8, y: -1.4, scale: 1, turn: 180 },
]

/**
 * Position of a margin grain by its centre: 'head' against the section's content box (left of the
 * content edge), 'corner' against the card grid (right of and below its bottom right corner).
 * mirrored (crumbs set) swaps the sides: right of the content edge, left of the grid's bottom left
 * corner, turned the other way.
 */
function grainStyle(grain: MarginGrain, anchor: 'head' | 'corner', mirrored = false) {
  let left: string
  if (anchor === 'head') {
    left = mirrored
      ? `calc(100% - var(--container-padding) + ${grain.x}rem)`
      : `calc(var(--container-padding) - ${grain.x}rem)`
  } else {
    left = mirrored ? `calc(${grain.x}rem * -1)` : `calc(100% + ${grain.x}rem)`
  }
  const top = anchor === 'head' ? `${grain.y}rem` : `calc(100% + ${grain.y}rem)`
  const turn = mirrored ? -grain.turn : grain.turn
  return { left, top, transform: `translate(-50%, -50%) scale(${grain.scale}) rotate(${turn}deg)` }
}

const listId = useId()
const expanded = ref(false)

/** The product shown enlarged and the image to start with */
const enlarged = ref<{ product: PublicProduct; start: number } | null>(null)
const lightboxOpen = ref(false)

function enlarge(product: PublicProduct, start: number) {
  enlarged.value = { product, start }
  lightboxOpen.value = true
}

/** Image in view per product (from the slider), so a click on the card opens that one */
const shownImage = ref<Record<number, number>>({})

/**
 * Click anywhere on a card with images: enlarge the image in view. Clicks on the slider's own
 * buttons (arrows, the image itself) are handled there. Keyboard users reach the same lightbox
 * through the slider's image button, so the card itself needs no focus.
 */
function onCardClick(product: PublicProduct, event: MouseEvent) {
  if (product.images.length === 0) return
  if ((event.target as Element).closest('button, a')) return
  enlarge(product, shownImage.value[product.id] ?? 0)
}

/** Main image first, the others in the order the team set */
function slidesOf(product: PublicProduct): SliderImage[] {
  return [...product.images]
    .sort((a, b) => Number(b.isPrimary) - Number(a.isPrimary))
    .map((image) => ({ src: image.url, alt: image.description || product.name }))
}

/** The same order for the lightbox (every product image has a URL) */
const lightboxImagesOf = (product: PublicProduct): LightboxImage[] =>
  slidesOf(product).map((slide) => ({ src: slide.src ?? '', alt: slide.alt }))

/** The toggle is needed at all, and on wide grids too (else only on narrow ones) */
const collapsible = computed(() => props.products.length > FIRST_ROW_NARROW)
const collapsibleWide = computed(() => props.products.length > FIRST_ROW_WIDE)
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

    <!-- Margin decorations (wide screens only, see CategoryDecoration) -->
    <template v-if="decoration === 'salt' || decoration === 'crumbs'">
      <BaseDecor
        v-for="(grain, i) in SALT_HEAD_GRAINS"
        :key="i"
        :kind="grain.cluster ? 'salt' : 'grain'"
        :size="grain.cluster ? 'md' : 'sm'"
        class="margin-decor"
        :style="grainStyle(grain, 'head', decoration === 'crumbs')"
      />
    </template>
    <template v-if="decoration === 'swirl'">
      <BaseDecor kind="swirl" color="white" class="margin-decor margin-decor--big margin-decor--top-left" />
      <BaseDecor kind="swirl" color="white" class="margin-decor margin-decor--left" />
      <BaseDecor kind="swirl" color="white" class="margin-decor margin-decor--big margin-decor--bottom-right" />
    </template>
    <template v-if="decoration === 'mixed'">
      <BaseDecor kind="swirl" color="sage" class="margin-decor margin-decor--big margin-decor--top-right" />
      <BaseDecor kind="swirl" color="sage" class="margin-decor margin-decor--right" />
      <BaseDecor kind="swirl" color="sage" class="margin-decor margin-decor--big margin-decor--bottom-left" />
    </template>

    <div class="category__head">
      <BaseHeading :eyebrow="eyebrow" :title="name">
        <!-- Conditional slot: without intro BaseHeading renders no empty lead block -->
        <template v-if="intro" #default>
          <p>{{ intro }}</p>
        </template>
      </BaseHeading>

      <div v-if="decoration" class="decor">
        <BaseDecor v-if="decoration === 'swirl'" kind="swirl" color="white" class="decor__swirl decor--narrow-only" />
        <template v-else-if="decoration === 'salt' || decoration === 'crumbs'">
          <BaseDecor kind="grain" size="sm" class="decor__grain decor--narrow-only" />
          <BaseDecor kind="salt" class="decor__salt decor--narrow-only" />
        </template>
        <template v-else>
          <BaseDecor kind="swirl" size="sm" color="sage" class="decor__swirl decor__swirl--small decor--narrow-only" />
          <BaseDecor kind="salt" class="decor__salt decor--narrow-only" />
          <BaseDecor kind="grain" size="sm" color="sage" class="decor__grain decor--narrow-only" />
        </template>
      </div>
    </div>

    <template v-if="products.length > 0">
      <div :id="listId" class="category__products" :class="{ 'category__products--collapsed': !expanded }">
        <BaseCardGrid as="ul" :columns="3">
          <li v-for="product in products" :key="product.id">
            <!-- Lift and offset shadow on hover, like the styleguide cards (user 2026-12-16) -->
            <BaseCard
              :title="product.name"
              :icon="icon"
              interactive
              :class="{ product__card: product.images.length > 0 }"
              @click="onCardClick(product, $event)"
            >
              <template v-if="product.images.length > 0" #media>
                <BaseSlider
                  :images="slidesOf(product)"
                  :label="`Bilder: ${product.name}`"
                  ratio="4 / 3"
                  frame="plain"
                  zoomable
                  @open="enlarge(product, $event)"
                  @change="shownImage[product.id] = $event"
                />
              </template>
              <p v-if="product.description" class="product__description">{{ product.description }}</p>
              <p v-if="product.price !== null" class="product__price">{{ formatPrice(product.price) }}</p>
            </BaseCard>
          </li>
        </BaseCardGrid>

        <!-- Salt set: grains at the cards' bottom right corner, crumbs set at the bottom left
             (wide screens only) -->
        <template v-if="decoration === 'salt' || decoration === 'crumbs'">
          <BaseDecor
            v-for="(grain, i) in SALT_CORNER_GRAINS"
            :key="i"
            kind="grain"
            size="sm"
            class="margin-decor"
            :style="grainStyle(grain, 'corner', decoration === 'crumbs')"
          />
        </template>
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

    <BaseLightbox
      v-model:open="lightboxOpen"
      :images="enlarged ? lightboxImagesOf(enlarged.product) : []"
      :title="enlarged?.product.name ?? ''"
      :start="enlarged?.start ?? 0"
    />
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

/*
 * Margin decorations: only from 96rem, where the page margin beside the content is at least
 * (96rem - 80rem) / 2 + --container-padding = 168px wide; below that the cards fill the width and
 * the heading row gets the compact decoration instead (.decor--narrow-only).
 * Placed against BaseSection's inner container, which is exactly --container-width (80rem) wide
 * from 96rem, centred: 50% - 50vw is the page's left edge, the margin is (100vw - 80rem) / 2; the
 * container's top and bottom are --space-xl inside the section (the section clips what sticks out).
 */
.margin-decor {
  position: absolute;
  display: none;
}

@media (min-width: 96rem) {
  .margin-decor {
    display: block;
  }

  .decor--narrow-only {
    display: none;
  }
}

/* .category raises the specificity over BaseDecor's own size classes */
.category .margin-decor--big {
  width: 16rem;
  height: 16rem;
}

/* Centred on the page's left edge, 3rem below the section top: only the outer rings show (128px) */
.margin-decor--top-left {
  top: calc(3rem - var(--space-xl) - 8rem);
  left: calc(50% - 50vw - 8rem);
  rotate: 40deg;
}

/* Small swirl in the middle of the left margin, 16rem below the section top */
.margin-decor--left {
  top: calc(16rem - var(--space-xl) - 2rem);
  left: calc(50% - 50vw + (100vw - 80rem) / 4 - 2rem);
  rotate: -30deg;
}

/* Bottom right, its centre 10rem above the section bottom. Its centre sits as far in from the page
   edge as the margin allows with 1.5rem to the content (margin + padding - 8rem - 1.5rem), at least
   on the edge: fully visible on very wide screens, peeking in from the edge on narrower ones */
.margin-decor--bottom-right {
  right: calc(
    50% - 50vw + max(0px, (100vw - 80rem) / 2 + var(--container-padding) - 9.5rem) - 8rem
  );
  bottom: calc(2rem - var(--space-xl));
  rotate: 160deg;
}

/* Mixed set: the swirl set mirrored, with a bigger top swirl and the bottom one on the page edge */

/* Bigger (20rem), its centre 5rem below the section top and as far in from the page edge as the
   margin allows with 1.5rem to the content (at least on the edge): more of it shows on wide screens */
.category .margin-decor--top-right {
  top: calc(5rem - var(--space-xl) - 10rem);
  right: calc(
    50% - 50vw + max(0px, (100vw - 80rem) / 2 + var(--container-padding) - 11.5rem) - 10rem
  );
  width: 20rem;
  height: 20rem;
  rotate: -50deg;
}

/* Small swirl in the middle of the right margin, below the big one */
.margin-decor--right {
  top: calc(22rem - var(--space-xl) - 2rem);
  right: calc(50% - 50vw + (100vw - 80rem) / 4 - 2rem);
  rotate: 60deg;
}

/* Centred on the page's left edge, its centre 10rem above the section bottom: half of it shows */
.margin-decor--bottom-left {
  bottom: calc(2rem - var(--space-xl));
  left: calc(50% - 50vw - 8rem);
  rotate: -65deg;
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

/* The salt set's corner grains are placed against the grid */
.category__products {
  position: relative;
}

/* A card with images opens them in big on click (onCardClick) */
.product__card {
  cursor: zoom-in;
}

/* Collapsed: the first row only. Mobile first: 1 card in one column, 3 from three columns on */
.category__products--collapsed :deep(.base-card-grid__grid > li:nth-child(n + 2)) {
  display: none;
}

@container (min-width: 48rem) {
  .category__products--collapsed :deep(.base-card-grid__grid > li:nth-child(n + 2):nth-child(-n + 3)) {
    display: flex;
  }
}

.category__toggle {
  display: flex;
  justify-content: center;
  margin-top: var(--space-lg);
}

/* 2 or 3 products all fit in the first row of three: the toggle is only needed on narrow grids */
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
