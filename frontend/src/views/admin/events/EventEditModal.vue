<script setup lang="ts">
import { computed, reactive, ref, useId, useTemplateRef, watch } from 'vue'
import {
  createEvent,
  deleteEvent,
  EVENT_DESCRIPTION_MAX,
  EVENT_LOCATION_MAX,
  EVENT_NAME_MAX,
  eventImagesApi,
  getEvent,
  updateEvent,
  type AdminEvent,
  type SaveEventRequest,
} from '@/api/events'
import type { AdminImage } from '@/api/images'
import AdminImagesEditor from '@/components/admin/AdminImagesEditor.vue'
import { useAdminErrors } from '@/components/admin/useAdminErrors'
import { useAuthStore } from '@/stores/auth'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseCheckbox from '@/components/base/BaseCheckbox.vue'
import BaseField from '@/components/base/BaseField.vue'
import BaseInput from '@/components/base/BaseInput.vue'
import BaseModal from '@/components/base/BaseModal.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseTextarea from '@/components/base/BaseTextarea.vue'

/**
 * Create an event (no `eventId`) or edit one: texts, dates, times and photos. The event is public at
 * once; once it is over it appears in the archive by itself. After creating, the modal stays open on
 * the new event so photos can be added right away (they need an event id).
 */
const props = defineProps<{
  /** Event to edit; null creates a new one */
  eventId: number | null
}>()
const emit = defineEmits<{
  /** Saved, photos changed or deleted; the page reloads its lists */
  changed: []
}>()
const open = defineModel<boolean>('open', { default: false })

const auth = useAuthStore()
const { messageFor } = useAdminErrors()
const formId = useId()

const canDelete = computed(() => auth.can('events.delete'))

/** The event being edited; set after creating, so the modal turns into the edit view */
const current = ref<AdminEvent | null>(null)
const loadingEvent = ref(false)
const form = reactive({
  name: '',
  location: '',
  description: '',
  startDate: '',
  startTime: '',
  endDate: '',
  endTime: '',
})
type FormField = keyof typeof form
const errors = reactive<Record<FormField, string>>({
  name: '',
  location: '',
  description: '',
  startDate: '',
  startTime: '',
  endDate: '',
  endTime: '',
})
const formError = ref('')
const savedNotice = ref('')
const saving = ref(false)
const confirmingDelete = ref(false)
const imagesEditor = useTemplateRef<InstanceType<typeof AdminImagesEditor>>('imagesEditor')
/** Changes on every open, so the images editor starts fresh and forgets unsaved descriptions */
const session = ref(0)

const hasStartTime = computed(() => form.startTime !== '')

/* Times and the last day only show when asked for, so a simple all-day event is just one date.
   Set from the loaded event; unticking clears the hidden values, so nothing invisible is saved */
const withTime = ref(false)
const multiDay = ref(false)
/** The options appear once there is a date (or when they already hold values) */
const showDateOptions = computed(() => form.startDate !== '' || withTime.value || multiDay.value)

watch(withTime, (checked) => {
  if (!checked) {
    form.startTime = ''
    form.endTime = ''
  }
})

watch(multiDay, (checked) => {
  if (!checked) form.endDate = ''
})
const descriptionHint = computed(() => {
  const left = EVENT_DESCRIPTION_MAX - form.description.trim().length
  const count = left >= 0 ? `noch ${left}` : `${-left} zu viel`
  return `Optional. Nur Text, höchstens ${EVENT_DESCRIPTION_MAX} Zeichen (${count}).`
})

watch(open, async (isOpen) => {
  if (!isOpen) return
  session.value++
  confirmingDelete.value = false
  savedNotice.value = ''
  current.value = null
  fill(null)
  if (props.eventId === null) return

  loadingEvent.value = true
  const opened = session.value
  try {
    const loaded = await getEvent(props.eventId)
    // Closed or reopened meanwhile: this answer is stale
    if (opened !== session.value) return
    if (loaded) {
      current.value = loaded
      fill(loaded)
    } else {
      formError.value = 'Diesen Termin gibt es nicht mehr. Die Liste wurde neu geladen.'
      emit('changed')
    }
  } catch (error) {
    formError.value = messageFor(error, 'Der Termin konnte nicht geladen werden.') ?? ''
  } finally {
    if (opened === session.value) loadingEvent.value = false
  }
})

// The backend allows an end time only together with a start time
watch(hasStartTime, (has) => {
  if (!has) form.endTime = ''
})

function fill(event: AdminEvent | null) {
  form.name = event?.name ?? ''
  form.location = event?.location ?? ''
  form.description = event?.description ?? ''
  form.startDate = event?.startDate ?? ''
  form.startTime = event?.startTime ?? ''
  form.endDate = event?.endDate ?? ''
  form.endTime = event?.endTime ?? ''
  withTime.value = form.startTime !== ''
  multiDay.value = form.endDate !== ''
  clearErrors()
}

function clearErrors() {
  for (const field of Object.keys(errors) as FormField[]) {
    errors[field] = ''
  }
  formError.value = ''
}

const orNull = (value: string) => (value.trim() === '' ? null : value.trim())

function request(): SaveEventRequest {
  return {
    name: form.name.trim(),
    location: form.location.trim(),
    description: orNull(form.description),
    startDate: form.startDate,
    startTime: orNull(form.startTime),
    // An end day equal to the start day means the same as none
    endDate: form.endDate === '' || form.endDate === form.startDate ? null : form.endDate,
    endTime: orNull(form.endTime),
  }
}

async function save() {
  clearErrors()
  savedNotice.value = ''
  // maxlength stops typing, but not an older, longer text loaded from the backend
  if (form.description.trim().length > EVENT_DESCRIPTION_MAX) {
    errors.description = `Bitte kürze die Beschreibung auf höchstens ${EVENT_DESCRIPTION_MAX} Zeichen.`
    return
  }

  saving.value = true
  try {
    const result = current.value ? await updateEvent(current.value.eventId, request()) : await createEvent(request())
    if (result.ok) {
      const created = current.value === null
      // Changed photo descriptions are part of this form; their errors show in the photos section
      const descriptionsSaved = created || ((await imagesEditor.value?.saveDescriptions()) ?? true)
      current.value = { ...result.value, images: current.value?.images ?? result.value.images }
      fill(result.value)
      emit('changed')
      if (created) {
        savedNotice.value = 'Termin angelegt. Jetzt kannst du Fotos hochladen.'
      } else if (descriptionsSaved) {
        open.value = false
      } else {
        formError.value = 'Der Termin ist gespeichert, aber nicht alle Bildbeschreibungen. Siehe Bilder.'
      }
    } else if (result.reason === 'invalid') {
      let atField = false
      for (const field of Object.keys(errors) as FormField[]) {
        errors[field] = result.errors[field]?.join(' ') ?? ''
        atField ||= errors[field] !== ''
      }
      formError.value = atField ? '' : 'Bitte prüfe deine Eingaben.'
    } else if (result.reason === 'conflict') {
      formError.value = result.message
    } else {
      formError.value = 'Diesen Termin gibt es nicht mehr. Die Liste wurde neu geladen.'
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
    const result = await deleteEvent(current.value.eventId)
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

function imagesChanged(images: AdminImage[]) {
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
    :eyebrow="eventId === null && !current ? 'Neuer Termin' : 'Termin bearbeiten'"
    :title="current?.name ?? (eventId === null ? 'Termin anlegen' : 'Termin')"
  >
    <p v-if="loadingEvent" role="status">Lade Termin …</p>

    <div v-else class="event-edit">
      <BaseNotice v-if="savedNotice">{{ savedNotice }}</BaseNotice>

      <form :id="formId" class="event-edit__form" @submit.prevent="save">
        <!-- What and where -->
        <div class="event-edit__pair">
          <BaseField label="Name" required :error="errors.name">
            <BaseInput v-model="form.name" :maxlength="EVENT_NAME_MAX" autocomplete="off" />
          </BaseField>

          <!-- No hints inside the side-by-side pairs: a hint pushes its input down, out of line with the
               neighbour. The example goes into the placeholder instead -->
          <BaseField label="Ort" required :error="errors.location">
            <BaseInput
              v-model="form.location"
              :maxlength="EVENT_LOCATION_MAX"
              autocomplete="off"
              placeholder="z. B. BBS I Lüneburg, Pausenhalle"
            />
          </BaseField>
        </div>

        <!-- When: one date by default; times and the last day only on request -->
        <fieldset class="event-edit__group">
          <legend class="event-edit__legend">Wann?</legend>

          <div class="event-edit__pair">
            <BaseField :label="multiDay ? 'Erster Tag' : 'Datum'" required :error="errors.startDate">
              <BaseInput v-model="form.startDate" type="date" />
            </BaseField>

            <BaseField v-if="multiDay" label="Letzter Tag" required :error="errors.endDate">
              <BaseInput v-model="form.endDate" type="date" :min="form.startDate || undefined" required />
            </BaseField>
          </div>

          <div v-if="showDateOptions" class="event-edit__options">
            <BaseCheckbox v-model="withTime">Mit Uhrzeit (sonst ganztägig)</BaseCheckbox>
            <BaseCheckbox v-model="multiDay">Geht über mehrere Tage</BaseCheckbox>
          </div>

          <div v-if="withTime" class="event-edit__pair">
            <BaseField label="Beginn" required :error="errors.startTime">
              <BaseInput v-model="form.startTime" type="time" required />
            </BaseField>
            <!-- The backend allows an end time only together with a start time -->
            <BaseField v-if="hasStartTime" label="Ende (optional)" :error="errors.endTime">
              <BaseInput v-model="form.endTime" type="time" />
            </BaseField>
          </div>
        </fieldset>

        <BaseField label="Beschreibung" :error="errors.description" :hint="descriptionHint">
          <BaseTextarea v-model="form.description" :rows="4" :maxlength="EVENT_DESCRIPTION_MAX" />
        </BaseField>

        <BaseNotice v-if="formError" tone="error">{{ formError }}</BaseNotice>
      </form>

      <AdminImagesEditor
        v-if="current"
        :key="session"
        ref="imagesEditor"
        :form-id="formId"
        :api="eventImagesApi(current.eventId)"
        :owner-name="current.name"
        :images="current.images"
        :can-upload="auth.can('images.upload')"
        :can-edit="auth.can('images.update')"
        :can-delete="auth.can('images.delete')"
        @changed="imagesChanged"
      />
      <p v-else class="event-edit__hint">Fotos kannst du hochladen, sobald der Termin angelegt ist.</p>

      <div v-if="current && confirmingDelete" class="event-edit__confirm">
        <p>„{{ current.name }}“ wird mit allen Fotos endgültig gelöscht, auch aus dem Archiv.</p>
        <div class="event-edit__buttons">
          <BaseButton variant="secondary" size="sm" :loading="saving" @click="remove">Ja, löschen</BaseButton>
          <BaseButton variant="text" size="sm" :disabled="saving" @click="confirmingDelete = false">
            Nicht löschen
          </BaseButton>
        </div>
      </div>
    </div>

    <template #actions>
      <BaseButton
        v-if="current && canDelete"
        variant="secondary"
        :disabled="saving || confirmingDelete"
        @click="confirmingDelete = true"
      >
        Löschen
      </BaseButton>
      <BaseButton variant="secondary" :disabled="saving" @click="open = false">Abbrechen</BaseButton>
      <BaseButton type="submit" :form="formId" :loading="saving" :disabled="loadingEvent">
        {{ current ? 'Speichern' : 'Anlegen' }}
      </BaseButton>
    </template>
  </BaseModal>
</template>

<style scoped>
.event-edit,
.event-edit__form {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
}

/* The form is the container for the pairs below */
.event-edit__form {
  container-type: inline-size;
}

/* One column on narrow screens; two fixed columns once the form is 30rem wide. Fixed columns keep
   a single field (date without a last day, start without an end) half wide and in line */
.event-edit__pair {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: var(--space-md);
  align-items: start;
}

/* "Wann?": a quiet group with a thin line on top, no box */
.event-edit__group {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
  min-width: 0;
  margin: 0;
  padding: var(--space-md) 0 0;
  border: 0;
  border-top: 1px solid var(--color-grey);
}

.event-edit__legend {
  /* float takes the legend out of the border line, so it sits inside the group like a heading */
  float: left;
  width: 100%;
  padding: 0;
  font-family: var(--font-display), serif;
  font-size: var(--text-lg);
  font-weight: var(--weight-heading);
}

.event-edit__options {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-xs) var(--space-lg);
}

@container (min-width: 30rem) {
  .event-edit__pair {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

.event-edit__hint {
  font-size: var(--text-sm);
}

.event-edit__confirm {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
  padding-top: var(--space-md);
  border-top: var(--border);
  font-size: var(--text-sm);
}

.event-edit__buttons {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-sm);
}
</style>
