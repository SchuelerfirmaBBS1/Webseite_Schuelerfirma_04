<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { Croissant, Hammer, Printer, type LucideIcon } from '@lucide/vue'
import {
  listPublicCategories,
  listPublicProducts,
  type PublicCategory,
  type PublicProduct,
} from '@/api/catalog'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import ProductCategorySection from '@/components/products/ProductCategorySection.vue'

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

    <BaseSection v-if="loading || loadError || orderedCategories.length === 0" tone="light">
      <p v-if="loading" role="status">Lade Produkte …</p>

      <div v-else-if="loadError" class="products__error">
        <BaseNotice tone="error">{{ loadError }}</BaseNotice>
        <BaseButton variant="secondary" size="sm" @click="load">Erneut versuchen</BaseButton>
      </div>

      <BaseNotice v-else>Hier erscheinen bald unsere Produkte.</BaseNotice>
    </BaseSection>

    <!-- Sections alternate light and cream (the header is cream) -->
    <template v-else>
      <ProductCategorySection
        v-for="(category, index) in orderedCategories"
        :key="category.id"
        :name="category.name"
        :products="productsOf(category)"
        :icon="areaOf(category)?.icon"
        :tone="index % 2 === 0 ? 'light' : 'cream'"
      />
    </template>
  </main>
</template>

<style scoped>
.products__error {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-md);
}
</style>
