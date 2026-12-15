<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { Pencil, Plus } from '@lucide/vue'
import {
  listCategories,
  listProducts,
  setPriceVisibility,
  type AdminCategory,
  type AdminProduct,
} from '@/api/products'
import { useAuthStore } from '@/stores/auth'
import { useAdminErrors } from '@/components/admin/useAdminErrors'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseCheckbox from '@/components/base/BaseCheckbox.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseSectionHead from '@/components/base/BaseSectionHead.vue'
import BaseSticker from '@/components/base/BaseSticker.vue'
import BaseTable, { type TableColumn } from '@/components/base/BaseTable.vue'
import CategoryModal from './CategoryModal.vue'
import ProductEditModal from './ProductEditModal.vue'
import { formatPrice, mainImage, productStatus } from './productFormat'

/**
 * Product management: one block per category (= one section with a slider on the website),
 * each product is one slide. Everyone with products.read sees the list; products.manage
 * creates and edits, products.toggle-price-visibility may switch prices on and off.
 */
const auth = useAuthStore()
const { messageFor } = useAdminErrors()

const canManage = computed(() => auth.can('products.manage'))
const canTogglePrice = computed(() => auth.can('products.toggle-price-visibility'))

const categories = ref<AdminCategory[]>([])
const products = ref<AdminProduct[]>([])
const loading = ref(true)
const loadError = ref('')
const rowError = ref('')
const togglingId = ref<number | null>(null)

const productOpen = ref(false)
const editingProduct = ref<AdminProduct | null>(null)
const newProductCategory = ref<number | undefined>()
const categoryOpen = ref(false)
const editingCategory = ref<AdminCategory | null>(null)

const columns: TableColumn[] = [
  { key: 'image', label: 'Bild', hideLabel: true },
  { key: 'name', label: 'Produkt' },
  { key: 'status', label: 'Webseite' },
  { key: 'price', label: 'Preis' },
  { key: 'actions', label: 'Aktionen', hideLabel: true, align: 'end' },
]

const productsOf = (category: AdminCategory) =>
  products.value.filter((product) => product.categoryId === category.categoryId)

async function load() {
  loadError.value = ''
  try {
    const [loadedCategories, loadedProducts] = await Promise.all([listCategories(), listProducts()])
    categories.value = loadedCategories
    products.value = loadedProducts
  } catch (error) {
    loadError.value = messageFor(error, 'Die Produkte konnten nicht geladen werden.') ?? ''
  } finally {
    loading.value = false
  }
}

function retry() {
  loading.value = true
  void load()
}

function createProductIn(category: AdminCategory) {
  editingProduct.value = null
  newProductCategory.value = category.categoryId
  productOpen.value = true
}

function editProduct(product: AdminProduct) {
  editingProduct.value = product
  productOpen.value = true
}

function editCategory(category: AdminCategory | null) {
  editingCategory.value = category
  categoryOpen.value = true
}

async function togglePrice(product: AdminProduct, visible: boolean) {
  rowError.value = ''
  togglingId.value = product.productId
  try {
    const result = await setPriceVisibility(product.productId, visible)
    if (result.ok) {
      products.value = products.value.map((other) =>
        other.productId === product.productId ? { ...other, isPriceVisible: visible } : other,
      )
    } else {
      rowError.value = 'Dieses Produkt gibt es nicht mehr. Die Liste wurde neu geladen.'
      await load()
    }
  } catch (error) {
    rowError.value = messageFor(error, 'Der Preis konnte nicht umgeschaltet werden.') ?? ''
  } finally {
    togglingId.value = null
  }
}

onMounted(load)
</script>

<template>
  <div class="products-page">
    <BaseSectionHead>
      <BaseHeading eyebrow="Verwaltung" title="Produkte" :level="1">
        <p>
          Jede Kategorie ist ein Bereich auf der Webseite, jedes Produkt ein Bild im Slider dort, mit
          Name, Beschreibung und auf Wunsch Preis.
        </p>
      </BaseHeading>
      <template v-if="canManage" #action>
        <BaseButton variant="secondary" :disabled="loading || loadError !== ''" @click="editCategory(null)">
          <BaseIcon :icon="Plus" />
          Kategorie anlegen
        </BaseButton>
      </template>
    </BaseSectionHead>

    <p v-if="loading" role="status">Lade Produkte …</p>

    <div v-else-if="loadError" class="products-page__error">
      <BaseNotice tone="error">{{ loadError }}</BaseNotice>
      <BaseButton variant="secondary" size="sm" @click="retry">Erneut versuchen</BaseButton>
    </div>

    <template v-else>
      <BaseNotice v-if="rowError" tone="error">{{ rowError }}</BaseNotice>

      <BaseNotice v-if="categories.length === 0">
        Es gibt noch keine Kategorien.
        <template v-if="canManage">Lege zuerst Print, Bite und Handwerk an.</template>
      </BaseNotice>

      <section
        v-for="category in categories"
        :key="category.categoryId"
        class="category"
        :aria-labelledby="`category-${category.categoryId}`"
      >
        <div class="category__head">
          <h2 :id="`category-${category.categoryId}`" class="category__title">{{ category.name }}</h2>
          <BaseSticker v-if="!category.isVisible" tone="cream">Ausgeblendet</BaseSticker>
          <div v-if="canManage" class="category__actions">
            <BaseButton variant="text" size="sm" @click="editCategory(category)">
              <BaseIcon :icon="Pencil" size="sm" />
              Kategorie bearbeiten<span class="sr-only">: {{ category.name }}</span>
            </BaseButton>
            <BaseButton variant="secondary" size="sm" @click="createProductIn(category)">
              <BaseIcon :icon="Plus" size="sm" />
              Produkt anlegen<span class="sr-only"> in {{ category.name }}</span>
            </BaseButton>
          </div>
        </div>

        <BaseTable
          :columns="columns"
          :rows="productsOf(category)"
          :row-key="(product) => product.productId"
          :caption="`Produkte in ${category.name}`"
        >
          <template #cell-image="{ row }">
            <img
              v-if="mainImage(row)"
              :src="mainImage(row)!.url"
              alt=""
              class="category__thumb"
              loading="lazy"
            />
            <span v-else class="category__no-image">Kein Bild</span>
          </template>
          <template #cell-name="{ row }">
            <strong>{{ row.name }}</strong>
          </template>
          <template #cell-status="{ row }">{{ productStatus(row) }}</template>
          <template #cell-price="{ row }">
            <span v-if="row.price === null">Kein Preis</span>
            <div v-else class="category__price">
              <span>{{ formatPrice(row.price) }}</span>
              <BaseCheckbox
                v-if="canTogglePrice"
                :model-value="row.isPriceVisible"
                :disabled="togglingId === row.productId"
                @update:model-value="togglePrice(row, $event)"
              >
                Zeigen<span class="sr-only">: Preis von {{ row.name }} auf der Webseite</span>
              </BaseCheckbox>
              <span v-else>{{ row.isPriceVisible ? 'wird gezeigt' : 'verborgen' }}</span>
            </div>
          </template>
          <template #cell-actions="{ row }">
            <BaseButton v-if="canManage" variant="secondary" size="sm" @click="editProduct(row)">
              <BaseIcon :icon="Pencil" size="sm" />
              Bearbeiten<span class="sr-only">: {{ row.name }}</span>
            </BaseButton>
          </template>
          <template #empty>
            <BaseNotice>Noch keine Produkte in {{ category.name }}.</BaseNotice>
          </template>
        </BaseTable>
      </section>
    </template>

    <!-- Only people who may change products get the forms -->
    <ProductEditModal
      v-if="canManage"
      v-model:open="productOpen"
      :product="editingProduct"
      :categories="categories"
      :category-id="newProductCategory"
      @changed="load"
    />
    <CategoryModal
      v-if="canManage"
      v-model:open="categoryOpen"
      :category="editingCategory"
      :product-count="editingCategory ? productsOf(editingCategory).length : 0"
      @changed="load"
    />
  </div>
</template>

<style scoped>
.products-page {
  display: flex;
  flex-direction: column;
  gap: var(--space-lg);
  max-width: var(--container-width);
}

.products-page__error {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-sm);
}

.category {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
}

.category__head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--space-sm);
}

.category__title {
  font-size: var(--text-xl);
}

/* Category actions on the right from the second line on phones, same line on wide screens */
.category__actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--space-sm);
  margin-left: auto;
}

.category__thumb {
  width: 4rem;
  aspect-ratio: 1 / 1;
  border-radius: var(--radius-sm);
  background: var(--color-cream);
  object-fit: cover;
}

.category__no-image {
  font-size: var(--text-sm);
}

.category__price {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--space-xs) var(--space-sm);
}
</style>
