<script setup lang="ts">
import { reactive, ref, useId, watch } from 'vue'
import {
  CATEGORY_NAME_MAX,
  createCategory,
  deleteCategory,
  updateCategory,
  type AdminCategory,
} from '@/api/products'
import { useAdminErrors } from '@/components/admin/useAdminErrors'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseCheckbox from '@/components/base/BaseCheckbox.vue'
import BaseField from '@/components/base/BaseField.vue'
import BaseInput from '@/components/base/BaseInput.vue'
import BaseModal from '@/components/base/BaseModal.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'

/**
 * Create a category (no `category`) or rename/show/hide/delete one. A category is one section
 * of the product page (Print, Bite, Handwerk); hiding it hides all of its products.
 */
const props = defineProps<{
  category: AdminCategory | null
  /** Number of products in the category; a category with products cannot be deleted */
  productCount: number
}>()
const emit = defineEmits<{
  /** Something changed; the page reloads its lists */
  changed: []
}>()
const open = defineModel<boolean>('open', { default: false })

const { messageFor } = useAdminErrors()
const formId = useId()

const form = reactive({ name: '', isVisible: true })
const nameError = ref('')
const formError = ref('')
const saving = ref(false)
const confirmingDelete = ref(false)

watch(open, (isOpen) => {
  if (!isOpen) return
  form.name = props.category?.name ?? ''
  form.isVisible = props.category?.isVisible ?? true
  nameError.value = ''
  formError.value = ''
  confirmingDelete.value = false
})

async function save() {
  nameError.value = ''
  formError.value = ''
  saving.value = true
  try {
    const request = { name: form.name.trim(), isVisible: form.isVisible }
    const result = props.category
      ? await updateCategory(props.category.categoryId, request)
      : await createCategory(request)
    if (result.ok) {
      emit('changed')
      open.value = false
    } else if (result.reason === 'invalid') {
      nameError.value = result.errors.name?.join(' ') ?? ''
      formError.value = nameError.value ? '' : 'Bitte prüfe deine Eingaben.'
    } else if (result.reason === 'conflict') {
      formError.value = result.message
    } else {
      formError.value = 'Diese Kategorie gibt es nicht mehr. Die Liste wurde neu geladen.'
      emit('changed')
    }
  } catch (error) {
    formError.value = messageFor(error, 'Speichern zurzeit nicht möglich. Bitte später erneut versuchen.') ?? ''
  } finally {
    saving.value = false
  }
}

async function remove() {
  if (!props.category) return
  formError.value = ''
  saving.value = true
  try {
    const result = await deleteCategory(props.category.categoryId)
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
</script>

<template>
  <BaseModal
    v-model:open="open"
    :eyebrow="category ? 'Kategorie bearbeiten' : 'Neue Kategorie'"
    :title="category?.name ?? 'Kategorie anlegen'"
  >
    <form :id="formId" class="category-form" @submit.prevent="save">
      <BaseField
        label="Name"
        required
        :error="nameError"
        hint="Wird auf der Webseite als Überschrift des Bereichs gezeigt, z. B. Print, Bite oder Handwerk."
      >
        <BaseInput v-model="form.name" :maxlength="CATEGORY_NAME_MAX" autocomplete="off" />
      </BaseField>

      <BaseCheckbox v-model="form.isVisible">Auf der Webseite zeigen</BaseCheckbox>

      <div v-if="category && confirmingDelete" class="category-form__confirm">
        <p>Die Kategorie „{{ category.name }}“ wird gelöscht.</p>
        <div class="category-form__buttons">
          <BaseButton variant="secondary" size="sm" :loading="saving" @click="remove">
            Ja, löschen
          </BaseButton>
          <BaseButton variant="text" size="sm" :disabled="saving" @click="confirmingDelete = false">
            Nicht löschen
          </BaseButton>
        </div>
      </div>

      <p v-if="category && productCount > 0" class="category-form__hint">
        Löschen geht erst, wenn die Kategorie leer ist ({{ productCount }}
        {{ productCount === 1 ? 'Produkt' : 'Produkte' }}). Zum Verstecken reicht der Haken oben.
      </p>

      <BaseNotice v-if="formError" tone="error">{{ formError }}</BaseNotice>
    </form>

    <template #actions>
      <BaseButton
        v-if="category"
        variant="secondary"
        :disabled="saving || confirmingDelete || productCount > 0"
        @click="confirmingDelete = true"
      >
        Löschen
      </BaseButton>
      <BaseButton variant="secondary" :disabled="saving" @click="open = false">Abbrechen</BaseButton>
      <BaseButton type="submit" :form="formId" :loading="saving">Speichern</BaseButton>
    </template>
  </BaseModal>
</template>

<style scoped>
.category-form {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
}

.category-form__hint {
  font-size: var(--text-sm);
}

.category-form__confirm {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
  padding-top: var(--space-md);
  border-top: var(--border);
  font-size: var(--text-sm);
}

.category-form__buttons {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-sm);
}
</style>
