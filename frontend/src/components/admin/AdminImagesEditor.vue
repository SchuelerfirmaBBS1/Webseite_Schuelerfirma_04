<script setup lang="ts">
import { ref, useId, useTemplateRef, watch } from 'vue'
import { ArrowDown, ArrowUp, ImagePlus, Trash2 } from '@lucide/vue'
import {
  IMAGE_DESCRIPTION_MAX,
  IMAGE_TYPES,
  MAX_FILES_PER_UPLOAD,
  type AdminImage,
  type ImagesApi,
} from '@/api/images'
import { useAdminErrors } from '@/components/admin/useAdminErrors'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseField from '@/components/base/BaseField.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseInput from '@/components/base/BaseInput.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseSticker from '@/components/base/BaseSticker.vue'

/**
 * Images of one owner (product or event): upload, description (alt text on the website), order,
 * main image and delete. Upload, order, main image and delete are saved at once (each has its own
 * endpoint). Descriptions are form fields: the owner's modal saves the changed ones with its own
 * "Speichern" via `saveDescriptions()`, and closing the modal without saving discards them.
 * The `can*` props only hide controls; the backend checks every request itself.
 */
const props = withDefaults(
  defineProps<{
    /** Endpoints of the owner, e.g. productImagesApi(id) */
    api: ImagesApi
    /** Name of the owner, read by screen readers on the delete buttons */
    ownerName: string
    images: AdminImage[]
    /** Id of the owner's form, so Enter in a description field submits it like the other fields */
    formId?: string
    /** images.upload (events) or the product permission */
    canUpload?: boolean
    /** Description, order and main image (images.update) */
    canEdit?: boolean
    /** images.delete */
    canDelete?: boolean
  }>(),
  { canUpload: true, canEdit: true, canDelete: true },
)
const emit = defineEmits<{
  /** The images changed; the parent replaces its copy */
  changed: [images: AdminImage[]]
}>()

const { messageFor } = useAdminErrors()
const fileInput = useTemplateRef<HTMLInputElement>('fileInput')
const titleId = useId()

const list = ref<AdminImage[]>([])
/** Typed descriptions per image id, saved by the product modal's "Speichern" */
const drafts = ref<Record<number, string>>({})
const busy = ref(false)
const uploading = ref(false)
const confirmingDelete = ref<number | null>(null)
const error = ref('')
const notice = ref('')

watch(
  () => props.images,
  (images) => {
    list.value = [...images].sort((a, b) => a.sortOrder - b.sortOrder)
    // Keep what was typed: the list is replaced after every immediate change (upload, order, ...)
    drafts.value = Object.fromEntries(
      list.value.map((image) => [image.imageId, drafts.value[image.imageId] ?? image.description ?? '']),
    )
  },
  { immediate: true },
)

function publish() {
  emit('changed', list.value)
}

function replaceImage(updated: AdminImage) {
  list.value = list.value.map((image) => (image.imageId === updated.imageId ? updated : image))
}

/** Runs a change, shows its error, and keeps the buttons disabled meanwhile. */
async function run(action: () => Promise<void>, fallback: string) {
  error.value = ''
  notice.value = ''
  busy.value = true
  try {
    await action()
  } catch (caught) {
    error.value = messageFor(caught, fallback) ?? ''
  } finally {
    busy.value = false
  }
}

/** Saves one image; a 404 means it was deleted elsewhere, so it leaves the list. */
async function save(image: AdminImage, changes: Partial<Pick<AdminImage, 'description' | 'sortOrder' | 'isPrimary'>>) {
  const result = await props.api.update(image.imageId, {
    description: image.description,
    sortOrder: image.sortOrder,
    isPrimary: image.isPrimary,
    ...changes,
  })
  if (result.ok) {
    replaceImage(result.value)
    return true
  }
  if (result.reason === 'invalid') {
    error.value = Object.values(result.errors).flat().join(' ') || 'Bitte prüfe deine Eingaben.'
  } else if (result.reason === 'not-found') {
    list.value = list.value.filter((other) => other.imageId !== image.imageId)
    error.value = 'Dieses Bild gibt es nicht mehr.'
  } else {
    error.value = result.message
  }
  return false
}

const draftOf = (image: AdminImage) => (drafts.value[image.imageId] ?? '').trim()
const isDirty = (image: AdminImage) => draftOf(image) !== (image.description ?? '')

/**
 * Saves every changed description (called by the owner's modal "Speichern").
 * Returns false if one failed; the error is shown here and the remaining ones are not sent.
 */
async function saveDescriptions(): Promise<boolean> {
  const changed = props.canEdit ? list.value.filter(isDirty) : []
  if (changed.length === 0) return true
  let ok = true
  await run(async () => {
    for (const image of changed) {
      const text = draftOf(image)
      if (!(await save(image, { description: text === '' ? null : text }))) {
        ok = false
        break
      }
    }
    publish()
  }, 'Die Bildbeschreibungen konnten nicht gespeichert werden.')
  return ok && error.value === ''
}

defineExpose({ saveDescriptions })

function makePrimary(image: AdminImage) {
  return run(async () => {
    if (await save(image, { isPrimary: true })) {
      // The backend takes the flag from the old main image
      list.value = list.value.map((other) => ({ ...other, isPrimary: other.imageId === image.imageId }))
    }
    publish()
  }, 'Das Hauptbild konnte nicht geändert werden.')
}

/** Moves an image one step and saves the positions that changed (positions become 0, 1, 2, ...). */
function move(index: number, step: -1 | 1) {
  return run(async () => {
    const reordered = [...list.value]
    const [moved] = reordered.splice(index, 1)
    reordered.splice(index + step, 0, moved!)
    for (const [position, image] of reordered.entries()) {
      if (image.sortOrder !== position && !(await save(image, { sortOrder: position }))) {
        break
      }
    }
    list.value.sort((a, b) => a.sortOrder - b.sortOrder)
    publish()
  }, 'Die Reihenfolge konnte nicht gespeichert werden.')
}

function remove(image: AdminImage) {
  return run(async () => {
    const result = await props.api.remove(image.imageId)
    confirmingDelete.value = null
    if (!result.ok && result.reason !== 'not-found') {
      error.value = 'Löschen nicht möglich.'
      return
    }
    list.value = list.value.filter((other) => other.imageId !== image.imageId)
    // The backend leaves the owner without main image when it is deleted; the first one takes over
    const first = list.value[0]
    if (image.isPrimary && first && props.canEdit) {
      await save(first, { isPrimary: true })
    }
    publish()
  }, 'Löschen zurzeit nicht möglich.')
}

async function upload(event: Event) {
  const input = event.target as HTMLInputElement
  const files = [...(input.files ?? [])]
  input.value = ''
  if (files.length === 0) return
  if (files.length > MAX_FILES_PER_UPLOAD) {
    error.value = `Bitte höchstens ${MAX_FILES_PER_UPLOAD} Bilder auf einmal hochladen.`
    return
  }
  uploading.value = true
  await run(async () => {
    const result = await props.api.upload(files)
    if (result.ok) {
      list.value = [...list.value, ...result.value].sort((a, b) => a.sortOrder - b.sortOrder)
      for (const image of result.value) {
        drafts.value[image.imageId] = image.description ?? ''
      }
      notice.value =
        result.value.length === 1 ? '1 Bild hochgeladen.' : `${result.value.length} Bilder hochgeladen.`
      publish()
    } else if (result.reason === 'too-large') {
      error.value = 'Die Bilder sind zu groß. Bitte weniger oder kleinere Bilder auf einmal hochladen.'
    } else if (result.reason === 'invalid') {
      error.value = Object.values(result.errors).flat().join(' ') || 'Diese Datei ist kein unterstütztes Bild.'
    } else if (result.reason === 'not-found') {
      error.value = 'Den Eintrag zu diesen Bildern gibt es nicht mehr.'
    } else {
      error.value = result.message
    }
  }, 'Hochladen zurzeit nicht möglich. Bitte später erneut versuchen.')
  uploading.value = false
}
</script>

<template>
  <section class="images" :aria-labelledby="titleId">
    <div class="images__head">
      <h3 :id="titleId" class="images__title">Bilder</h3>
      <BaseButton
        v-if="canUpload"
        variant="secondary"
        size="sm"
        :loading="uploading"
        :disabled="busy"
        @click="fileInput?.click()"
      >
        <BaseIcon :icon="ImagePlus" size="sm" />
        Bilder hochladen
      </BaseButton>
      <input
        v-if="canUpload"
        ref="fileInput"
        class="sr-only"
        type="file"
        :accept="IMAGE_TYPES"
        multiple
        tabindex="-1"
        aria-hidden="true"
        @change="upload"
      />
    </div>
    <p class="images__hint">
      JPEG, PNG oder WebP, bis zu {{ MAX_FILES_PER_UPLOAD }} auf einmal. Das Hauptbild erscheint auf der
      Webseite. Die Beschreibung lesen Screenreader vor, sie sollte also sagen, was zu sehen ist.
      Hochladen, Reihenfolge, Hauptbild und Löschen gelten sofort, Beschreibungen erst mit „Speichern“.
    </p>

    <BaseNotice v-if="error" tone="error">{{ error }}</BaseNotice>
    <BaseNotice v-else-if="notice">{{ notice }}</BaseNotice>

    <p v-if="list.length === 0" class="images__empty">Noch keine Bilder.</p>

    <ol v-else class="images__list">
      <li v-for="(image, index) in list" :key="image.imageId" class="images__item">
        <div class="images__media">
          <img :src="image.url" :alt="image.description ?? ''" class="images__thumb" loading="lazy" />
          <BaseSticker v-if="image.isPrimary" tone="blue" class="images__sticker">Hauptbild</BaseSticker>
        </div>

        <div class="images__body">
          <BaseField label="Bildbeschreibung">
            <BaseInput
              v-model="drafts[image.imageId]"
              :maxlength="IMAGE_DESCRIPTION_MAX"
              :form="formId"
              :readonly="!canEdit"
              autocomplete="off"
            />
          </BaseField>

          <div v-if="confirmingDelete === image.imageId" class="images__confirm">
            <p>Dieses Bild wird endgültig gelöscht.</p>
            <div class="images__actions">
              <BaseButton variant="secondary" size="sm" :disabled="busy" @click="remove(image)">
                Ja, löschen
              </BaseButton>
              <BaseButton variant="text" size="sm" :disabled="busy" @click="confirmingDelete = null">
                Nicht löschen
              </BaseButton>
            </div>
          </div>

          <div v-else class="images__actions">
            <template v-if="canEdit">
              <BaseButton v-if="!image.isPrimary" variant="text" size="sm" :disabled="busy" @click="makePrimary(image)">
                Als Hauptbild<span class="sr-only">: Bild {{ index + 1 }}</span>
              </BaseButton>
              <BaseButton variant="text" size="sm" :disabled="busy || index === 0" @click="move(index, -1)">
                <BaseIcon :icon="ArrowUp" size="sm" />
                Nach vorne<span class="sr-only">: Bild {{ index + 1 }}</span>
              </BaseButton>
              <BaseButton
                variant="text"
                size="sm"
                :disabled="busy || index === list.length - 1"
                @click="move(index, 1)"
              >
                <BaseIcon :icon="ArrowDown" size="sm" />
                Nach hinten<span class="sr-only">: Bild {{ index + 1 }}</span>
              </BaseButton>
            </template>
            <BaseButton
              v-if="canDelete"
              variant="text"
              size="sm"
              :disabled="busy"
              @click="confirmingDelete = image.imageId"
            >
              <BaseIcon :icon="Trash2" size="sm" />
              Löschen<span class="sr-only">: Bild {{ index + 1 }} von {{ ownerName }}</span>
            </BaseButton>
          </div>
        </div>
      </li>
    </ol>
  </section>
</template>

<style scoped>
.images {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
  padding-top: var(--space-md);
  border-top: var(--border);
}

.images__head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-sm);
}

.images__title {
  font-size: var(--text-lg);
}

.images__hint,
.images__empty {
  font-size: var(--text-sm);
}

.images__list {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
  margin: 0;
  padding: 0;
  list-style: none;
}

/* Thumbnail above the fields on phones, beside them from 48rem */
.images__item {
  display: grid;
  gap: var(--space-sm);
}

@media (min-width: 48rem) {
  .images__item {
    grid-template-columns: 8rem 1fr;
    align-items: start;
  }
}

/* The padding keeps the "Hauptbild" sticker (half below the photo) clear of the next image */
.images__media {
  position: relative;
  width: 8rem;
  padding-bottom: var(--space-sm);
}

.images__thumb {
  width: 100%;
  aspect-ratio: 1 / 1;
  border-radius: var(--radius-sm);
  background: var(--color-cream);
  object-fit: cover;
}

/* Centred on the bottom edge of the thumbnail (accent rule: exactly on the edge) */
.images__sticker {
  position: absolute;
  bottom: var(--space-sm);
  left: 50%;
  translate: -50% 50%;
}

.images__body,
.images__confirm {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-xs);
}

/* The description field uses the full width; the action buttons keep their own */
.images__body > :deep(.base-field) {
  align-self: stretch;
}

.images__confirm {
  font-size: var(--text-sm);
}

.images__actions {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-xs) var(--space-sm);
}
</style>
