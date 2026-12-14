<script setup lang="ts">
import { computed, ref, useId } from 'vue'
import { Package, type LucideIcon } from '@lucide/vue'
import type { PublicProduct } from '@/api/catalog'
import BaseCard from '@/components/base/BaseCard.vue'
import BaseCardGrid from '@/components/base/BaseCardGrid.vue'
import BaseExpandButton from '@/components/base/BaseExpandButton.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseModal from '@/components/base/BaseModal.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import BaseSlider, { type SliderImage } from '@/components/base/BaseSlider.vue'
import { formatPrice } from '@/utils/price'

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
    <BaseHeading :eyebrow="eyebrow" :title="name">
      <!-- Conditional slot: without intro BaseHeading renders no empty lead block -->
      <template v-if="intro" #default>
        <p>{{ intro }}</p>
      </template>
    </BaseHeading>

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
