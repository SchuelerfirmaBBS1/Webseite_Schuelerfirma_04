<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import {
  deleteContactRequest,
  getContactRequest,
  resendContactRequestEmail,
  updateContactRequestStatus,
  type ContactRequest,
} from '@/api/contactRequests'
import { useAdminErrors } from '@/components/admin/useAdminErrors'
import { useAuthStore } from '@/stores/auth'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseModal from '@/components/base/BaseModal.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import { formatDateTime } from '../users/userFormat'

/**
 * One contact request with its message. The texts come from strangers, so they are shown only as
 * text (interpolation, never v-html). Archivieren sets the status Done, Wiederherstellen back to New.
 */
const props = defineProps<{
  /** Request to show; null shows nothing */
  requestId: number | null
}>()
const emit = defineEmits<{
  /** Status changed or deleted; the page reloads its list */
  changed: []
}>()
const open = defineModel<boolean>('open', { default: false })

const auth = useAuthStore()
const { messageFor } = useAdminErrors()

const request = ref<ContactRequest | null>(null)
const loading = ref(false)
const busy = ref(false)
const error = ref('')
const notice = ref('')
const confirmingDelete = ref(false)
/** Changes on every open, so a late answer of an earlier open is ignored */
let session = 0

const archived = computed(() => request.value?.status === 'Done')
const fullName = computed(() => (request.value ? `${request.value.firstName} ${request.value.lastName}` : ''))
/** Answer in the own mail program, with "Re:" and the subject filled in */
const replyHref = computed(() =>
  request.value
    ? `mailto:${request.value.email}?subject=${encodeURIComponent(`Re: ${request.value.subject}`)}`
    : undefined,
)

watch(open, async (isOpen) => {
  if (!isOpen || props.requestId === null) return
  const opened = ++session
  request.value = null
  error.value = ''
  notice.value = ''
  confirmingDelete.value = false
  loading.value = true
  try {
    const loaded = await getContactRequest(props.requestId)
    if (opened !== session) return
    if (loaded) {
      request.value = loaded
    } else {
      error.value = 'Diese Anfrage gibt es nicht mehr. Die Liste wurde neu geladen.'
      emit('changed')
    }
  } catch (failure) {
    error.value = messageFor(failure, 'Die Anfrage konnte nicht geladen werden.') ?? ''
  } finally {
    if (opened === session) loading.value = false
  }
})

async function setStatus() {
  if (!request.value) return
  busy.value = true
  error.value = ''
  try {
    const result = await updateContactRequestStatus(request.value.contactRequestId, archived.value ? 'New' : 'Done')
    if (result.ok || result.reason === 'not-found') {
      emit('changed')
      open.value = false
    } else {
      error.value = 'Ändern nicht möglich.'
    }
  } catch (failure) {
    error.value = messageFor(failure, 'Ändern zurzeit nicht möglich. Bitte später erneut versuchen.') ?? ''
  } finally {
    busy.value = false
  }
}

async function remove() {
  if (!request.value) return
  busy.value = true
  error.value = ''
  try {
    const result = await deleteContactRequest(request.value.contactRequestId)
    if (result.ok || result.reason === 'not-found') {
      emit('changed')
      open.value = false
    } else {
      error.value = 'Löschen nicht möglich.'
    }
  } catch (failure) {
    error.value = messageFor(failure, 'Löschen zurzeit nicht möglich. Bitte später erneut versuchen.') ?? ''
  } finally {
    busy.value = false
    confirmingDelete.value = false
  }
}

async function resend() {
  if (!request.value) return
  busy.value = true
  error.value = ''
  notice.value = ''
  try {
    const result = await resendContactRequestEmail(request.value.contactRequestId)
    if (result.ok) {
      notice.value = 'Die Benachrichtigung wird an die hinterlegte Adresse verschickt.'
    } else if (result.reason === 'conflict') {
      error.value = result.message
    } else {
      error.value = 'Verschicken nicht möglich.'
    }
  } catch (failure) {
    error.value = messageFor(failure, 'Verschicken zurzeit nicht möglich. Bitte später erneut versuchen.') ?? ''
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <BaseModal v-model:open="open" size="lg" eyebrow="Kontaktanfrage" :title="request?.subject ?? 'Anfrage'">
    <p v-if="loading" role="status">Lade Anfrage …</p>

    <div v-else class="request">
      <template v-if="request">
        <dl class="request__facts">
          <div>
            <dt>Von</dt>
            <dd>{{ fullName }}</dd>
          </div>
          <div>
            <dt>E-Mail</dt>
            <dd><a :href="`mailto:${request.email}`">{{ request.email }}</a></dd>
          </div>
          <div>
            <dt>Eingegangen</dt>
            <dd>{{ formatDateTime(request.createdAt) }}</dd>
          </div>
        </dl>

        <!-- Text only: pre-wrap keeps the visitor's line breaks -->
        <p class="request__message">{{ request.message }}</p>

        <BaseNotice v-if="notice">{{ notice }}</BaseNotice>

        <div v-if="confirmingDelete" class="request__confirm">
          <p>Die Anfrage von {{ fullName }} wird endgültig gelöscht.</p>
          <div class="request__buttons">
            <BaseButton variant="secondary" size="sm" :loading="busy" @click="remove">Ja, löschen</BaseButton>
            <BaseButton variant="text" size="sm" :disabled="busy" @click="confirmingDelete = false">
              Nicht löschen
            </BaseButton>
          </div>
        </div>
      </template>

      <BaseNotice v-if="error" tone="error">{{ error }}</BaseNotice>
    </div>

    <template v-if="request" #actions>
      <BaseButton
        v-if="auth.can('contact-requests.delete')"
        variant="secondary"
        :disabled="busy || confirmingDelete"
        @click="confirmingDelete = true"
      >
        Löschen
      </BaseButton>
      <BaseButton v-if="auth.can('emails.manage')" variant="secondary" :disabled="busy" @click="resend">
        Benachrichtigung erneut senden
      </BaseButton>
      <BaseButton
        v-if="auth.can('contact-requests.update')"
        variant="secondary"
        :loading="busy"
        @click="setStatus"
      >
        {{ archived ? 'Wiederherstellen' : 'Archivieren' }}
      </BaseButton>
      <BaseButton :href="replyHref">Antworten</BaseButton>
    </template>
  </BaseModal>
</template>

<style scoped>
.request {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
}

/* Who, address and date side by side once there is room */
.request__facts {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(12rem, 100%), 1fr));
  gap: var(--space-sm) var(--space-md);
  margin: 0;
}

.request__facts dt {
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
  text-transform: uppercase;
}

.request__facts dd {
  margin: 0;
  overflow-wrap: anywhere;
}

.request__message {
  padding: var(--space-md);
  border-radius: var(--radius-sm);
  background: var(--color-cream);
  line-height: var(--leading-body);
  white-space: pre-wrap;
  overflow-wrap: anywhere;
}

.request__confirm {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
  padding-top: var(--space-md);
  border-top: var(--border);
  font-size: var(--text-sm);
}

.request__buttons {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-sm);
}
</style>
