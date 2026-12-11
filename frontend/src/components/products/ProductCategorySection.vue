<script setup lang="ts">
import { computed, ref } from 'vue'
import type { PublicProduct } from '@/api/catalog'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseMediaText from '@/components/base/BaseMediaText.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import BaseSlider, { type SliderImage } from '@/components/base/BaseSlider.vue'
import { formatPrice } from '@/utils/price'

/**
 * One category of the product page: a slider with one slide per product (its main image) and,
 * beside it, the heading of the category and the text of the product in view.
 * All product texts sit in the same grid cell and only the current one is visible, so the column
 * is as tall as the longest text and nothing jumps while sliding.
 */
const props = withDefaults(
  defineProps<{
    name: string
    products: PublicProduct[]
    eyebrow?: string
    intro?: string
    tone?: 'light' | 'cream'
    /** Slider on the right instead of the left (alternate between sections) */
    reverse?: boolean
  }>(),
  { tone: 'light', reverse: false },
)

const current = ref(0)

/** The main image, else the first one; without images the slide shows a placeholder */
const slides = computed<SliderImage[]>(() =>
  props.products.map((product) => {
    const image = product.images.find((candidate) => candidate.isPrimary) ?? product.images[0]
    return { src: image?.url, alt: image?.description || product.name }
  }),
)
</script>

<template>
  <BaseSection :tone="tone" class="category">
    <BaseMediaText v-if="products.length > 0" :reverse="reverse">
      <template #media>
        <BaseSlider :images="slides" :label="`Produkte: ${name}`" ratio="1 / 1" @change="current = $event" />
      </template>

      <BaseHeading :eyebrow="eyebrow" :title="name">
        <p v-if="intro">{{ intro }}</p>
      </BaseHeading>

      <div class="category__products">
        <article
          v-for="(product, index) in products"
          :key="product.id"
          class="product"
          :class="{ 'product--hidden': index !== current }"
          :aria-hidden="index !== current ? 'true' : undefined"
        >
          <p v-if="products.length > 1" class="product__count">{{ index + 1 }} / {{ products.length }}</p>
          <h3 class="product__name">{{ product.name }}</h3>
          <p v-if="product.description" class="product__description">{{ product.description }}</p>
          <p v-if="product.price !== null" class="product__price">{{ formatPrice(product.price) }}</p>
        </article>
      </div>
    </BaseMediaText>

    <template v-else>
      <BaseHeading :eyebrow="eyebrow" :title="name">
        <p v-if="intro">{{ intro }}</p>
      </BaseHeading>
      <p class="category__soon">Hier kommen bald Produkte dazu.</p>
    </template>
  </BaseSection>
</template>

<style scoped>
/* Stacks every product text in one cell; the tallest sets the height */
.category__products {
  display: grid;
  width: 100%;
  padding-top: var(--space-md);
  border-top: var(--border);
}

.product {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  grid-area: 1 / 1;
}

.product--hidden {
  visibility: hidden;
}

.product__count {
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
}

.product__name {
  font-size: var(--text-lg);
}

/* Keeps the team's line breaks from the admin textarea */
.product__description {
  max-width: 36rem;
  white-space: pre-line;
}

.product__price {
  margin-top: var(--space-xs);
  color: var(--color-blue);
  font-size: var(--text-lg);
  font-weight: var(--weight-bold);
}

.category__soon {
  margin-top: var(--space-md);
}
</style>
