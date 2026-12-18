
<script setup lang="ts">
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'

const { t, locale } = useI18n({ useScope: 'global' })

type Category = 'PRINT' | 'HANDWERK'
type Filter = 'ALLE' | Category

interface Product {
  id: number
  name: string
  price: number
  category: Category
  image: string
}

interface ProductGroup {
  category: Category
  number: string
  kicker: string
  products: Product[]
}

const products: Product[] = [
  {
    id: 1,
    name: 'Schlüsselanhänger',
    price: 4.5,
    category: 'PRINT',
    image: '/images/3D-Druck-Anhänger.png',
  },
  {
    id: 2,
    name: 'Holz-Dekoobjekt',
    price: 12,
    category: 'HANDWERK',
    image: '/images/Handwerk-Ente.png',
  },
]

const filters: Filter[] = ['ALLE', 'PRINT', 'HANDWERK']
const activeFilter = ref<Filter>('ALLE')

const selectedProduct = ref<Product | null>(null)
const productDialog = ref<HTMLDialogElement | null>(null)

const visibleProducts = computed(() => {
  if (activeFilter.value === 'ALLE') {
    return products
  }

  return products.filter(
    product => product.category === activeFilter.value,
  )
})

const productGroups = computed<ProductGroup[]>(() => [
  {
    category: 'PRINT',
    number: '01',
    kicker: 'products.printKicker',
    products: visibleProducts.value.filter(
      product => product.category === 'PRINT',
    ),
  },
  {
    category: 'HANDWERK',
    number: '02',
    kicker: 'products.craftKicker',
    products: visibleProducts.value.filter(
      product => product.category === 'HANDWERK',
    ),
  },
])

const priceFormatter = computed(() => {
  const language = locale.value.startsWith('en') ? 'en-GB' : 'de-DE'

  return new Intl.NumberFormat(language, {
    style: 'currency',
    currency: 'EUR',
  })
})

function formatPrice(price: number): string {
  return priceFormatter.value.format(price)
}

function getFilterLabel(filter: Filter): string {
  const labels: Record<Filter, string> = {
    ALLE: 'products.all',
    PRINT: 'products.print',
    HANDWERK: 'products.craft',
  }

  return t(labels[filter])
}

function openProduct(product: Product): void {
  selectedProduct.value = product

  if (productDialog.value && !productDialog.value.open) {
    productDialog.value.showModal()
  }
}

function closeProduct(): void {
  productDialog.value?.close()
}

function getCategoryLabel(category: Category): string {
  return category === 'PRINT'
    ? t('products.print')
    : t('products.craft')
}
</script>

<template>
  <div class="catalog-page">
    <main>
      <!-- Einstieg -->
      <section id="produkte" class="page-intro">
        <div class="intro-container">
          <div class="intro-label">
            <span class="intro-line" aria-hidden="true"></span>
            <span>{{ t('products.introLabel') }}</span>
          </div>

          <h1>
            <span>{{ t('products.titleFirst') }}</span>
            <span>{{ t('products.titleSecond') }}</span>
          </h1>

          <p class="intro-description">
            {{ t('products.introDescription') }}
          </p>
        </div>
      </section>

      <!-- Filter -->
      <section
        class="filter-area"
        :aria-label="t('products.filterLabel')"
      >
        <span class="filter-title">
          {{ t('products.discover') }}
        </span>

        <div class="filter-buttons">
          <button
            v-for="filter in filters"
            :key="filter"
            type="button"
            :class="{ active: activeFilter === filter }"
            :aria-pressed="activeFilter === filter"
            @click="activeFilter = filter"
          >
            {{ getFilterLabel(filter) }}
          </button>
        </div>

        <span class="product-count" aria-live="polite">
          {{ visibleProducts.length }}
          {{
            visibleProducts.length === 1
              ? t('products.product')
              : t('products.products')
          }}
        </span>
      </section>

      <!-- Produktkategorien -->
      <section
        v-for="group in productGroups"
        :id="group.category === 'PRINT' ? 'print' : 'handwerk'"
        :key="group.category"
        class="category-section"
        :class="group.category === 'PRINT' ? 'print-section' : 'craft-section'"
      >
        <template v-if="group.products.length">
          <div class="category-heading">
            <div class="category-title">
              <span class="category-number">
                {{ group.number }}
              </span>

              <div>
                <span class="category-kicker">
                  {{ t(group.kicker) }}
                </span>

                <h2>
                  {{ getCategoryLabel(group.category) }}
                </h2>
              </div>
            </div>

            <span
              v-if="group.category === 'PRINT'"
              class="category-decoration"
              aria-hidden="true"
            >
              ✳
            </span>

            <div
              v-else
              class="bbs2-blob"
              aria-label="Kooperation mit der BBS II"
            >
              <span>{{ t('products.cooperationLabel') }}</span>
              <strong>BBS II</strong>
            </div>
          </div>

          <div class="product-grid">
            <article
              v-for="(product, index) in group.products"
              :key="product.id"
              class="product-card"
              :class="[
                group.category === 'PRINT' ? 'print-card' : 'craft-card',
                { 'card-offset': index % 2 === 1 },
              ]"
            >
              <button
                class="product-image"
                type="button"
                :aria-label="t('products.imageAlt', { name: product.name })"
                @click="openProduct(product)"
              >
                <span class="image-number">
                  {{ String(index + 1).padStart(2, '0') }}
                </span>

                <img
                  :src="product.image"
                  :alt="product.name"
                  loading="lazy"
                  decoding="async"
                />

                <span class="image-zoom" aria-hidden="true">
                  ↗
                </span>
              </button>

              <div class="product-details">
                <div class="product-text">
                  <span class="product-category">
                    {{ getCategoryLabel(product.category) }}
                  </span>

                  <h3>{{ product.name }}</h3>
                </div>

                <span class="product-price">
                  {{ formatPrice(product.price) }}
                </span>
              </div>
            </article>
          </div>
        </template>
      </section>

      <!-- Keine Produkte -->
      <section
        v-if="visibleProducts.length === 0"
        class="empty-state"
      >
        <span class="empty-decoration" aria-hidden="true">✳</span>

        <h2>{{ t('products.emptyTitle') }}</h2>

        <p>{{ t('products.emptyDescription') }}</p>
      </section>

      <!-- Zurück nach oben -->
      <div class="back-to-top">
        <a href="#produkte">
          {{ t('products.backToTop') }}
          <span aria-hidden="true">↑</span>
        </a>
      </div>
    </main>

    <!-- Vergrößerte Produktansicht -->
    <dialog
      ref="productDialog"
      class="image-dialog"
      :aria-label="t('products.enlargedView')"
      @click.self="closeProduct"
      @close="selectedProduct = null"
    >
      <button
        class="dialog-close"
        type="button"
        :aria-label="t('products.closeImage')"
        @click="closeProduct"
      >
        ×
      </button>

      <div v-if="selectedProduct" class="dialog-content">
        <div class="dialog-image">
          <img
            :src="selectedProduct.image"
            :alt="selectedProduct.name"
          />
        </div>

        <div class="dialog-caption">
          <span>
            {{ getCategoryLabel(selectedProduct.category) }}
          </span>

          <h2>{{ selectedProduct.name }}</h2>

          <strong>
            {{ formatPrice(selectedProduct.price) }}
          </strong>
        </div>
      </div>
    </dialog>
  </div>
</template>


<style>
:root {
  --pb-dark: #1e222c;
  --pb-blue: #4d648a;
  --pb-olive: #777659;
  --pb-gray: #8b949b;
  --pb-accent: #d9a477;

  --pb-paper: #f5f4ef;
  --pb-white: #f8f7f3;
  --pb-blue-light: #dce2eb;
  --pb-olive-light: #e4e1d5;
  --pb-olive-image: #e6e1d2;
}

* {
  box-sizing: border-box;
}

html {
  scroll-behavior: smooth;
  scroll-padding-top: 2rem;
}

body {
  margin: 0;
  background: var(--pb-paper);
  color: var(--pb-dark);
  font-family: Arial, Helvetica, sans-serif;
}

button,
a {
  font: inherit;
}

a {
  color: inherit;
}

button:focus-visible,
a:focus-visible {
  outline: 3px solid var(--pb-accent);
  outline-offset: 5px;
}

.catalog-page {
  width: 100%;
  overflow-x: clip;
}

/* Einheitlicher Seitenkopf */

.page-intro {
  padding: 3.5rem 7% 3rem;
  background: var(--pb-paper);
}

.intro-container {
  width: 100%;
  max-width: 1250px;
  margin: 0 auto;
}

.intro-label {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: var(--pb-olive);
  font-size: 0.7rem;
  font-weight: 800;
  letter-spacing: 0.13em;
}

.intro-line {
  width: 25px;
  height: 2px;
  background: var(--pb-accent);
}

.intro-container h1 {
  display: flex;
  flex-wrap: wrap;
  gap: 0.2em;
  margin: 1.2rem 0 1rem;
  font-size: clamp(3rem, 5vw, 4.7rem);
  font-weight: 800;
  letter-spacing: -0.075em;
  line-height: 0.98;
}

.intro-container h1 span:first-child {
  color: var(--pb-dark);
}

.intro-container h1 span:last-child {
  color: var(--pb-blue);
}

.intro-description {
  max-width: 520px;
  margin: 1.5rem 0 0;
  color: #656b73;
  font-size: 1rem;
  line-height: 1.7;
}

/* Filter */

.filter-area {
  position: relative;
  z-index: 2;
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 1.2rem;
  padding: 1.1rem 10%;
  background: var(--pb-white);
  border-top: 1px solid rgb(30 34 44 / 5%);
  border-bottom: 1px solid rgb(30 34 44 / 5%);
}

.filter-title {
  font-size: 0.78rem;
  font-weight: 900;
  letter-spacing: 0.1em;
}

.filter-buttons {
  display: flex;
  flex-wrap: wrap;
  gap: 0.6rem;
}

.filter-buttons button {
  min-height: 42px;
  padding: 0.6rem 1.2rem;
  border: 1.5px solid var(--pb-dark);
  border-radius: 30px;
  background: transparent;
  color: var(--pb-dark);
  font-size: 0.88rem;
  font-weight: 800;
  cursor: pointer;
  transition:
    background 180ms ease,
    color 180ms ease,
    border-color 180ms ease,
    transform 180ms ease;
}

.filter-buttons button:hover {
  border-color: var(--pb-accent);
  background: #f1e2d4;
  transform: translateY(-2px);
}

.filter-buttons button.active {
  border-color: var(--pb-dark);
  background: var(--pb-dark);
  color: white;
}

.product-count {
  margin-left: auto;
  font-size: 0.9rem;
  font-weight: 800;
  color: var(--pb-olive);
}

/* Kategorien */

.category-section {
  padding: 3.5rem 10% 4.5rem;
  background: var(--pb-dark);
  color: white;
}

.print-section,
.craft-section {
  background: var(--pb-dark);
  color: white;
}

/* KategorieÃ¼berschriften */

.category-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 2.5rem;
  padding-bottom: 1.2rem;
  border-bottom: 1px solid rgb(255 255 255 / 18%);
}

.category-title {
  display: flex;
  align-items: center;
  gap: 1.1rem;
}

.category-number {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 48px;
  height: 48px;
  flex-shrink: 0;
  border-radius: 50%;
  background: var(--pb-accent);
  color: var(--pb-dark);
  font-size: 0.9rem;
  font-weight: 900;
}

.category-kicker {
  display: block;
  margin-bottom: 0.15rem;
  color: var(--pb-accent);
  font-size: 0.68rem;
  font-weight: 900;
  letter-spacing: 0.13em;
}

.category-title h2 {
  margin: 0;
  color: white;
  font-size: clamp(2.6rem, 5vw, 4.2rem);
  line-height: 0.95;
  letter-spacing: -0.07em;
}

.category-decoration {
  color: var(--pb-accent);
  font-size: 3.8rem;
  line-height: 1;
  transform: rotate(15deg);
}

/* Produktkarten */

.product-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 1.5rem;
  align-items: start;
}

.product-card {
  min-width: 0;
  overflow: hidden;
  border: 1px solid rgb(30 34 44 / 8%);
  border-radius: 25px 8px 25px 8px;
  background: #fff;
  color: var(--pb-dark);
  box-shadow: 0 3px 12px rgb(0 0 0 / 12%);
  transition:
    transform 0.25s ease,
    box-shadow 0.25s ease;
}

.product-card.card-offset {
  margin-top: 1.2rem;
  border-radius: 8px 25px 8px 25px;
}

.product-card:hover {
  transform: translateY(-5px);
  box-shadow: 0 14px 30px rgb(0 0 0 / 22%);
}

/* BildflÃ¤chen */

.product-image {
  position: relative;
  display: flex;
  width: 100%;
  min-height: 230px;
  aspect-ratio: 4 / 3;
  align-items: center;
  justify-content: center;
  padding: 1.5rem;
  overflow: hidden;
  border: none;
  cursor: zoom-in;
  isolation: isolate;
}

.print-card .product-image {
  background: #dce3ec;
}

.craft-card .product-image {
  background: var(--pb-olive-image);
}

/* Produktbilder */

.product-image img {
  position: relative;
  z-index: 1;
  display: block;
  width: 100%;
  height: 100%;
  object-fit: contain;
  transition: transform 0.35s ease;
}

.product-image:hover img {
  transform: scale(1.06);
}

/* Bildnummer */

.image-number {
  position: absolute;
  z-index: 2;
  top: 1.2rem;
  left: 1.3rem;
  display: grid;
  place-items: center;
  width: 30px;
  height: 30px;
  border-radius: 50%;
  background: var(--pb-accent);
  color: var(--pb-dark);
  font-size: 0.68rem;
  font-weight: 900;
}

/* Zoom-Symbol */

.image-zoom {
  position: absolute;
  z-index: 2;
  right: 1rem;
  bottom: 1rem;
  display: flex;
  align-items: center;
  justify-content: center;
  width: 38px;
  height: 38px;
  border-radius: 50%;
  background: var(--pb-white);
  color: var(--pb-dark);
  font-size: 1.1rem;
  transition:
    transform 0.2s ease,
    background 0.2s ease;
}

.product-image:hover .image-zoom {
  transform: rotate(45deg);
  background: var(--pb-accent);
}

/* Produktinformationen */

.product-details {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1.5rem;
  padding: 1.4rem 1.5rem;
}

.product-text {
  min-width: 0;
}

.product-category {
  display: inline-block;
  margin-bottom: 0.55rem;
  color: var(--pb-blue);
  font-size: 0.65rem;
  font-weight: 900;
  letter-spacing: 0.12em;
}

.craft-card .product-category {
  color: var(--pb-olive);
}

.product-details h3 {
  margin: 0;
  color: var(--pb-dark);
  font-size: 1.2rem;
  font-weight: 800;
  letter-spacing: -0.045em;
  overflow-wrap: anywhere;
}

.product-price {
  flex-shrink: 0;
  color: var(--pb-dark);
  font-size: 1.1rem;
  font-weight: 900;
  white-space: nowrap;
}

/* Leerer Zustand */

.empty-state {
  position: relative;
  padding: 5rem 10%;
  text-align: center;
  background: var(--pb-olive-light);
}

.empty-decoration {
  display: block;
  margin-bottom: 1rem;
  color: var(--pb-accent);
  font-size: 3rem;
}

.empty-state h2 {
  margin: 0 0 0.8rem;
  font-size: clamp(1.5rem, 4vw, 2.2rem);
}

.empty-state p {
  margin: 0;
  line-height: 1.6;
}
.bbs2-blob {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;

  width: 145px;
  height: 135px;
  padding: 1rem;

  border-radius: 48% 52% 42% 58% / 55% 42% 58% 45%;
  background: #d9a477;
  color: #1e222c;

  text-align: center;
  transform: rotate(7deg);
  box-shadow: 4px 5px 0 rgba(30, 34, 44, 0.15);

  transition:
    transform 0.3s ease,
    box-shadow 0.3s ease;
}

.bbs2-blob:hover {
  transform: rotate(0deg) scale(1.07);
  box-shadow: 6px 7px 0 rgba(30, 34, 44, 0.18);
}

.bbs2-blob span {
  max-width: 115px;
  font-size: 0.72rem;
  font-weight: 800;
  line-height: 1.4;
  letter-spacing: 0.06em;
  text-transform: uppercase;
  color: #1e222c;
}

.bbs2-blob strong {
  margin-top: 0.3rem;
  color: #1e222c;
  font-size: 2rem;
  font-weight: 950;
  letter-spacing: -0.07em;
}

/* ZurÃ¼ck-Link */

.back-to-top {
  display: flex;
  justify-content: flex-end;
  padding: 1.8rem 10%;
  background: var(--pb-paper);
}

.back-to-top a {
  padding-bottom: 0.4rem;
  border-bottom: 2px solid var(--pb-accent);
  font-weight: 800;
  text-decoration: none;
  transition: color 180ms ease;
}

.back-to-top a span {
  display: inline-block;
  margin-left: 0.3rem;
  transition: transform 180ms ease;
}

.back-to-top a:hover {
  color: var(--pb-blue);
}

.back-to-top a:hover span {
  transform: translateY(-3px);
}

/* Bilddialog */

.image-dialog {
  position: fixed;
  width: min(950px, calc(100% - 2rem));
  max-width: none;
  max-height: 92vh;
  padding: 0;
  overflow: auto;
  border: 1px solid rgb(255 255 255 / 20%);
  background: var(--pb-dark);
  color: white;
}

.image-dialog::backdrop {
  background: rgb(15 18 25 / 88%);
}

.dialog-close {
  position: absolute;
  z-index: 3;
  top: 1rem;
  right: 1rem;
  width: 46px;
  height: 46px;
  border: 2px solid white;
  border-radius: 50%;
  background: var(--pb-dark);
  color: white;
  font-size: 2rem;
  line-height: 1;
  cursor: pointer;
}

.dialog-close:hover {
  border-color: var(--pb-accent);
  background: var(--pb-accent);
  color: var(--pb-dark);
}

.dialog-image {
  display: grid;
  place-items: center;
  min-height: 250px;
  padding: 2rem;
  background: var(--pb-white);
}

.dialog-image img {
  display: block;
  width: 100%;
  max-height: 65vh;
  object-fit: contain;
}

.dialog-caption {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 1rem 2rem;
  padding: 1.5rem 2rem 2rem;
}

.dialog-caption > span {
  color: var(--pb-accent);
  font-size: 0.8rem;
  font-weight: 900;
  letter-spacing: 0.08em;
}

.dialog-caption h2 {
  flex: 1;
  min-width: 150px;
  margin: 0;
  font-size: clamp(1.5rem, 4vw, 2.2rem);
}

.dialog-caption strong {
  font-size: 1.3rem;
  white-space: nowrap;
}

/* Tablet und Smartphone */

@media (max-width: 700px) {
  .page-intro {
    padding: 2.5rem 7% 2rem;
  }

  .intro-container h1 {
    font-size: clamp(2.8rem, 11vw, 4rem);
  }

  .intro-description {
    font-size: 0.95rem;
  }

  .filter-area {
    gap: 0.9rem;
    padding: 1.2rem 7%;
  }

  .filter-buttons {
    width: 100%;
  }

  .filter-buttons button {
    flex: 1;
    padding-inline: 0.8rem;
  }

  .product-count {
    margin-left: 0;
  }

  .category-section {
    padding: 2.8rem 7% 3.5rem;
  }

  .category-heading {
    margin-bottom: 2rem;
  }

  .category-title {
    gap: 0.8rem;
  }

  .category-number {
    width: 40px;
    height: 40px;
    font-size: 0.8rem;
  }

  .category-title h2 {
    font-size: 2.8rem;
  }

  .category-kicker {
    font-size: 0.6rem;
  }

  .category-decoration {
    font-size: 2.8rem;
  }

  .product-grid {
    grid-template-columns: 1fr;
    gap: 1.2rem;
  }

  .product-card.card-offset {
    margin-top: 0;
  }

  .product-card:hover {
    transform: translateY(-2px);
  }

  .product-image {
    min-height: 190px;
  }

  .product-details {
    padding: 1.2rem;
  }

  .product-details h3 {
    font-size: 1.15rem;
  }

  .back-to-top {
    padding: 1.8rem 7%;
  }

  .dialog-caption {
    padding: 1.2rem;
  }

  .bbs2-blob {
    width: 112px;
    height: 105px;
    padding: 0.6rem;
  }

  .bbs2-blob span {
    font-size: 0.6rem;
  }

  .bbs2-blob strong {
    font-size: 1.6rem;
  }
}

@media (max-width: 380px) {
  .product-details {
    align-items: flex-start;
    flex-direction: column;
    gap: 0.8rem;
  }

  .product-price {
    font-size: 1.1rem;
  }

  .filter-buttons button {
    padding-inline: 0.5rem;
    font-size: 0.78rem;
  }

  .category-title h2 {
    font-size: 2.4rem;
  }
}

/* Barrierefreiheit */

@media (prefers-reduced-motion: reduce) {
  *,
  *::before,
  *::after {
    scroll-behavior: auto !important;
    transition-duration: 0.01ms !important;
    animation-duration: 0.01ms !important;
    animation-iteration-count: 1 !important;
  }
}

@media (forced-colors: active) {
  .filter-buttons button.active {
    border: 2px solid Highlight;
  }

  button:focus-visible,
  a:focus-visible {
    outline: 3px solid Highlight;
  }
}
</style>
