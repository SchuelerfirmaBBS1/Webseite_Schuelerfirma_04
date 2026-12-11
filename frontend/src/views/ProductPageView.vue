<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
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

// Product page (#23): one section per category, each with a slider of its products.
// Everything comes from /admin/produkte; only the area intros below are fixed texts.

/** Eyebrow and intro of the main areas, in the order they appear; other categories follow by name.
 *  PLACEHOLDER copy, to be confirmed by the team. */
const AREAS: { name: string; eyebrow: string; intro: string }[] = [
  {
    name: 'Print',
    eyebrow: '3D-Druck',
    intro: 'Entworfen und gedruckt bei uns in der Schule, zum Beispiel unsere Schlüsselanhänger.',
  },
  {
    name: 'Bite',
    eyebrow: 'Selbst gebacken',
    intro: 'Frisch gebacken am Verkaufstag, zum Beispiel unsere Pizzaschnecken.',
  },
  {
    name: 'Handwerk',
    eyebrow: 'Handgemacht',
    intro: 'Von Hand gefertigt, unter anderem in Zusammenarbeit mit der BBS II.',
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

    <!-- Sections alternate light and cream (the header is cream) and the slider changes sides -->
    <template v-else>
      <ProductCategorySection
        v-for="(category, index) in orderedCategories"
        :key="category.id"
        :name="category.name"
        :products="productsOf(category)"
        :eyebrow="areaOf(category)?.eyebrow"
        :intro="areaOf(category)?.intro"
        :tone="index % 2 === 0 ? 'light' : 'cream'"
        :reverse="index % 2 === 1"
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
