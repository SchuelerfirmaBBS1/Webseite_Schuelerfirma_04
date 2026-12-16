<script setup lang="ts">
import { computed, reactive, ref, useId, useTemplateRef, watch } from 'vue'
import {
  createProduct,
  deleteProduct,
  PRODUCT_DESCRIPTION_MAX,
  PRODUCT_NAME_MAX,
  productImagesApi,
  updateProduct,
  type AdminCategory,
  type AdminProduct,
  type ProductImage,
} from '@/api/products'
import AdminImagesEditor from '@/components/admin/AdminImagesEditor.vue'
import { useAdminErrors } from '@/components/admin/useAdminErrors'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseCheckbox from '@/components/base/BaseCheckbox.vue'
import BaseField from '@/components/base/BaseField.vue'
import BaseInput from '@/components/base/BaseInput.vue'
import BaseModal from '@/components/base/BaseModal.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseSelect from '@/components/base/BaseSelect.vue'
import BaseTextarea from '@/components/base/BaseTextarea.vue'
import { parsePrice, priceInputValue } from './productFormat'

/**
 * Create a product (no `product`) or edit one: texts, category, price, visibility and images.
 * One product is one slide in its category's slider on the website. After creating, the modal
 * stays open on the new product so images can be added right away (they need a product id).
 */
const props = defineProps<{
  product: AdminProduct | null
  categories: AdminCategory[]
  /** Preselected category when creating, e.g. from the section the button was in */
  categoryId?: number
}>()
const emit = defineEmits<{
  /** Saved, images changed or deleted; the page reloads its list */
  changed: []
}>()
const open = defineModel<boolean>('open', { default: false })

const { messageFor } = useAdminErrors()
const formId = useId()

/** The product being edited; set after creating, so the modal turns into the edit view */
const current = ref<AdminProduct | null>(null)
const form = reactive({
  categoryId: '',
  name: '',
  description: '',
  price: '',
  isPriceVisible: false,
  isActive: true,
})
const errors = reactive({ categoryId: '', name: '', description: '', price: '' })
const formError = ref('')
const savedNotice = ref('')
const saving = ref(false)
const confirmingDelete = ref(false)
const imagesEditor = useTemplateRef<InstanceType<typeof AdminImagesEditor>>('imagesEditor')
/** Changes on every open, so the images editor starts fresh and forgets unsaved descriptions */
const session = ref(0)

const categoryOptions = computed(() =>
  props.categories.map((category) => ({ value: String(category.categoryId), label: category.name })),
)
const hasPrice = computed(() => form.price.trim() !== '')
/** Counted like on save: without leading and trailing spaces */
const descriptionHint = computed(() => {
  const left = PRODUCT_DESCRIPTION_MAX - form.description.trim().length
  const count = left >= 0 ? `noch ${left}` : `${-left} zu viel`
  return `Steht auf der Produktkarte unter dem Namen. Nur Text, höchstens ${PRODUCT_DESCRIPTION_MAX} Zeichen (${count}).`
})

watch(open, (isOpen) => {
  if (!isOpen) return
  session.value++
  current.value = props.product
  fill(props.product)
  confirmingDelete.value = false
  savedNotice.value = ''
})

// Without a price there is nothing to show
watch(hasPrice, (has) => {
  if (!has) form.isPriceVisible = false
})

function fill(product: AdminProduct | null) {
  const fallbackCategory = props.categoryId ?? props.categories[0]?.categoryId
  form.categoryId = String(product?.categoryId ?? fallbackCategory ?? '')
  form.name = product?.name ?? ''
  form.description = product?.description ?? ''
  form.price = priceInputValue(product?.price ?? null)
  form.isPriceVisible = product?.isPriceVisible ?? false
  form.isActive = product?.isActive ?? true
  clearErrors()
}

function clearErrors() {
  errors.categoryId = ''
  errors.name = ''
  errors.description = ''
  errors.price = ''
  formError.value = ''
}

async function save() {
  clearErrors()
  savedNotice.value = ''
  const price = parsePrice(form.price)
  if (Number.isNaN(price)) {
    errors.price = 'Bitte einen Preis wie 3,50 eingeben oder das Feld leer lassen.'
  }
  const description = form.description.trim()
  // maxlength stops typing, but not an older, longer text loaded from the backend
  if (description.length > PRODUCT_DESCRIPTION_MAX) {
    errors.description = `Bitte kürze die Beschreibung auf höchstens ${PRODUCT_DESCRIPTION_MAX} Zeichen.`
  }
  if (errors.price || errors.description) return
  const request = {
    categoryId: Number(form.categoryId),
    name: form.name.trim(),
    description: description === '' ? null : description,
    price,
    isPriceVisible: price !== null && form.isPriceVisible,
    isActive: form.isActive,
  }

  saving.value = true
  try {
    const result = current.value
      ? await updateProduct(current.value.productId, request)
      : await createProduct(request)
    if (result.ok) {
      const created = current.value === null
      // Changed image descriptions are part of this form; their errors show in the images section
      const descriptionsSaved = created || ((await imagesEditor.value?.saveDescriptions()) ?? true)
      current.value = { ...result.value, images: current.value?.images ?? result.value.images }
      fill(result.value)
      emit('changed')
      if (created) {
        savedNotice.value = 'Produkt angelegt. Jetzt kannst du Bilder hochladen.'
      } else if (descriptionsSaved) {
        open.value = false
      } else {
        formError.value = 'Das Produkt ist gespeichert, aber nicht alle Bildbeschreibungen. Siehe Bilder.'
      }
    } else if (result.reason === 'invalid') {
      errors.categoryId = result.errors.categoryId?.join(' ') ?? ''
      errors.name = result.errors.name?.join(' ') ?? ''
      errors.description = result.errors.description?.join(' ') ?? ''
      errors.price = result.errors.price?.join(' ') ?? ''
      const atField = errors.categoryId || errors.name || errors.description || errors.price
      formError.value = atField ? '' : 'Bitte prüfe deine Eingaben.'
    } else if (result.reason === 'conflict') {
      formError.value = result.message
    } else {
      formError.value = 'Dieses Produkt gibt es nicht mehr. Die Liste wurde neu geladen.'
      emit('changed')
    }
  } catch (error) {
    formError.value = messageFor(error, 'Speichern zurzeit nicht möglich. Bitte später erneut versuchen.') ?? ''
  } finally {
    saving.value = false
  }
}

async function remove() {
  if (!current.value) return
  formError.value = ''
  saving.value = true
  try {
    const result = await deleteProduct(current.value.productId)
    if (result.ok || result.reason === 'not-found') {
      emit('changed')
      open.value = false
    } else {
      formError.value = result.reason === 'conflict' ? result.message : 'Löschen nicht möglich.'
    }
  } catch (error) {
    formError.value = messageFor(error, 'Löschen zurzeit nicht möglich. Bitte später erneut versuchen.') ?? ''
  } finally {
    saving.value = false
    confirmingDelete.value = false
  }
}

function imagesChanged(images: ProductImage[]) {
  if (current.value) {
    current.value = { ...current.value, images }
  }
  emit('changed')
}
</script>

<template>
  <BaseModal
    v-model:open="open"
    size="lg"
    :eyebrow="current ? 'Produkt bearbeiten' : 'Neues Produkt'"
    :title="current?.name ?? 'Produkt anlegen'"
  >
    <div class="product-edit">
      <BaseNotice v-if="savedNotice">{{ savedNotice }}</BaseNotice>

      <form :id="formId" class="product-edit__form" @submit.prevent="save">
        <BaseField label="Kategorie" required :error="errors.categoryId">
          <BaseSelect v-model="form.categoryId" :options="categoryOptions" />
        </BaseField>

        <BaseField label="Name" required :error="errors.name">
          <BaseInput v-model="form.name" :maxlength="PRODUCT_NAME_MAX" autocomplete="off" />
        </BaseField>

        <BaseField
          label="Beschreibung"
          :error="errors.description"
          :hint="descriptionHint"
        >
          <BaseTextarea v-model="form.description" :rows="3" :maxlength="PRODUCT_DESCRIPTION_MAX" />
        </BaseField>

        <div class="product-edit__price">
          <BaseField label="Preis in Euro" :error="errors.price" hint="Zum Beispiel 3,50. Leer lassen, wenn es keinen Preis gibt.">
            <BaseInput v-model="form.price" inputmode="decimal" autocomplete="off" />
          </BaseField>
          <BaseCheckbox v-model="form.isPriceVisible" :disabled="!hasPrice">
            Preis auf der Webseite zeigen (unter der Beschreibung)
          </BaseCheckbox>
        </div>

        <BaseCheckbox v-model="form.isActive">Produkt auf der Webseite zeigen</BaseCheckbox>

        <BaseNotice v-if="formError" tone="error">{{ formError }}</BaseNotice>
      </form>

      <AdminImagesEditor
        v-if="current"
        :key="session"
        ref="imagesEditor"
        :form-id="formId"
        :api="productImagesApi(current.productId)"
        :owner-name="current.name"
        :images="current.images"
        @changed="imagesChanged"
      />
      <p v-else class="product-edit__hint">Bilder kannst du hochladen, sobald das Produkt angelegt ist.</p>

      <div v-if="current && confirmingDelete" class="product-edit__confirm">
        <p>„{{ current.name }}“ wird mit allen Bildern endgültig gelöscht.</p>
        <div class="product-edit__buttons">
          <BaseButton variant="secondary" size="sm" :loading="saving" @click="remove">Ja, löschen</BaseButton>
          <BaseButton variant="text" size="sm" :disabled="saving" @click="confirmingDelete = false">
            Nicht löschen
          </BaseButton>
        </div>
      </div>
    </div>

    <template #actions>
      <BaseButton
        v-if="current"
        variant="secondary"
        :disabled="saving || confirmingDelete"
        @click="confirmingDelete = true"
      >
        Löschen
      </BaseButton>
      <BaseButton variant="secondary" :disabled="saving" @click="open = false">
        Abbrechen
      </BaseButton>
      <BaseButton type="submit" :form="formId" :loading="saving">
        {{ current ? 'Speichern' : 'Anlegen' }}
      </BaseButton>
    </template>
  </BaseModal>
</template>

<style scoped>
.product-edit,
.product-edit__form {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
}

.product-edit__price {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
}

.product-edit__hint {
  font-size: var(--text-sm);
}

.product-edit__confirm {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
  padding-top: var(--space-md);
  border-top: var(--border);
  font-size: var(--text-sm);
}

.product-edit__buttons {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-sm);
}
</style>
