<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import {
  listPublicCategories,
  listPublicProducts,
  type PublicCategory,
  type PublicProduct,
} from '@/api/catalog'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseCard from '@/components/base/BaseCard.vue'
import BaseCardGrid from '@/components/base/BaseCardGrid.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseImage from '@/components/base/BaseImage.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import { formatPrice } from '@/utils/price'

// BARE BONES (#23): shows everything the team enters in /admin/produkte, to check the data flow.
// The final design (one slider per category) replaces the card grids later.

/** Order of the main areas on the site; other categories follow by name */
const AREA_ORDER = ['Print', 'Bite', 'Handwerk']

const categories = ref<PublicCategory[]>([])
const products = ref<PublicProduct[]>([])
const loading = ref(true)
const loadError = ref('')

const orderedCategories = computed(() => {
  const rank = (category: PublicCategory) => {
    const index = AREA_ORDER.indexOf(category.name)
    return index === -1 ? AREA_ORDER.length : index
  }
  // Array.sort is stable, so categories outside AREA_ORDER keep the API's name order
  return [...categories.value].sort((a, b) => rank(a) - rank(b))
})

const productsOf = (category: PublicCategory) =>
  products.value.filter((product) => product.categoryId === category.id)

/** The main image, else the first one */
const mainImage = (product: PublicProduct) =>
  product.images.find((image) => image.isPrimary) ?? product.images[0] ?? null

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
    <BaseSection as="header" tone="cream" spacing="md">
      <BaseHeading eyebrow="Unsere Produkte" title="Print, Bite und Handwerk" :level="1">
        <p>Alles, was wir in der Schülerfirma drucken, backen und bauen.</p>
      </BaseHeading>
    </BaseSection>

    <BaseSection tone="light">
      <p v-if="loading" role="status">Lade Produkte …</p>

      <div v-else-if="loadError" class="products__error">
        <BaseNotice tone="error">{{ loadError }}</BaseNotice>
        <BaseButton variant="secondary" size="sm" @click="load">Erneut versuchen</BaseButton>
      </div>

      <BaseNotice v-else-if="orderedCategories.length === 0">
        Hier erscheinen bald unsere Produkte.
      </BaseNotice>

      <div v-else class="products">
        <section
          v-for="category in orderedCategories"
          :key="category.id"
          class="products__category"
          :aria-labelledby="`kategorie-${category.id}`"
        >
          <h2 :id="`kategorie-${category.id}`" class="products__title">{{ category.name }}</h2>

          <BaseCardGrid v-if="productsOf(category).length > 0" as="ul" :columns="3">
            <li v-for="product in productsOf(category)" :key="product.id">
              <BaseCard :title="product.name" :level="3">
                <template #media>
                  <BaseImage
                    :src="mainImage(product)?.url"
                    :alt="mainImage(product)?.description ?? ''"
                    ratio="1 / 1"
                    frame="plain"
                  />
                </template>
                <p v-if="product.description" class="products__description">{{ product.description }}</p>
                <p v-if="product.price !== null" class="products__price">{{ formatPrice(product.price) }}</p>
              </BaseCard>
            </li>
          </BaseCardGrid>

          <p v-else>Hier kommen bald Produkte dazu.</p>
        </section>
      </div>
    </BaseSection>
  </main>
</template>

<style scoped>
.products,
.products__category,
.products__error {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
}

.products {
  gap: var(--space-xl);
}

.products__error {
  align-items: flex-start;
}

.products__title {
  font-size: var(--text-xl);
}

/* Keeps the team's line breaks from the admin textarea */
.products__description {
  white-space: pre-line;
}

.products__price {
  margin-top: var(--space-xs);
  font-weight: var(--weight-bold);
}
</style>
