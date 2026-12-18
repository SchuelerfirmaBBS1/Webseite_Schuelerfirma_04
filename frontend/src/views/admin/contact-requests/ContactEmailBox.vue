<script setup lang="ts">
import { computed, onMounted, ref, useId } from 'vue'
import { getSettings, updateContactEmail } from '@/api/contactRequests'
import { useAdminErrors } from '@/components/admin/useAdminErrors'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseField from '@/components/base/BaseField.vue'
import BaseInput from '@/components/base/BaseInput.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'

/**
 * Small box on the Kontaktanfragen page: the address that gets a notification mail for every new
 * request. Only shown with settings.manage (the page checks that). Without an address the requests
 * are still saved and listed here, only the mail is missing.
 */
const { messageFor } = useAdminErrors()
const formId = useId()

const saved = ref<string | null>(null)
const email = ref('')
const loading = ref(true)
const saving = ref(false)
const error = ref('')
const fieldError = ref('')
const notice = ref('')

const unchanged = computed(() => email.value.trim() === (saved.value ?? ''))

async function load() {
  loading.value = true
  error.value = ''
  try {
    saved.value = (await getSettings()).contactEmail
    email.value = saved.value ?? ''
  } catch (failure) {
    error.value = messageFor(failure, 'Die Adresse konnte nicht geladen werden.') ?? ''
  } finally {
    loading.value = false
  }
}

async function save() {
  fieldError.value = ''
  error.value = ''
  notice.value = ''
  saving.value = true
  try {
    const result = await updateContactEmail(email.value.trim())
    if (result.ok) {
      saved.value = result.value.contactEmail
      email.value = saved.value ?? ''
      const waiting = result.value.requeuedEmails
      notice.value =
        waiting > 0
          ? `Gespeichert. ${waiting === 1 ? 'Eine wartende Mail wird' : `${waiting} wartende Mails werden`} jetzt verschickt.`
          : 'Gespeichert. Neue Anfragen gehen ab jetzt an diese Adresse.'
    } else if (result.reason === 'invalid') {
      fieldError.value = result.errors.contactEmail?.join(' ') ?? 'Bitte prüfe die Adresse.'
    } else {
      error.value = 'Speichern nicht möglich.'
    }
  } catch (failure) {
    error.value = messageFor(failure, 'Speichern zurzeit nicht möglich. Bitte später erneut versuchen.') ?? ''
  } finally {
    saving.value = false
  }
}

onMounted(load)
</script>

<template>
  <section class="contact-email" aria-labelledby="contact-email-title">
    <h2 id="contact-email-title" class="contact-email__title">Weiterleitung per E-Mail.</h2>

    <p v-if="loading" role="status">Lade Adresse …</p>

    <template v-else>
      <p v-if="saved" class="contact-email__text">
        Jede neue Anfrage geht zusätzlich als E-Mail an <strong>{{ saved }}</strong>.
      </p>
      <BaseNotice v-else>
        Noch keine Adresse hinterlegt. Anfragen werden gespeichert und hier angezeigt, aber nicht per E-Mail weitergeleitet.
      </BaseNotice>

      <form :id="formId" class="contact-email__form" @submit.prevent="save">
        <BaseField label="E-Mail-Adresse" required :error="fieldError">
          <BaseInput v-model="email" type="email" autocomplete="email" maxlength="320" required />
        </BaseField>
        <BaseButton type="submit" variant="secondary" :loading="saving" :disabled="unchanged">Speichern</BaseButton>
      </form>

      <BaseNotice v-if="notice">{{ notice }}</BaseNotice>
    </template>

    <BaseNotice v-if="error" tone="error">{{ error }}</BaseNotice>
  </section>
</template>

<style scoped>
/* White card like the other admin boxes */
.contact-email {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
  padding: var(--space-md);
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
}

.contact-email__title {
  font-size: var(--text-lg);
}

.contact-email__text {
  font-size: var(--text-sm);
}

/* Field and button side by side once there is room; the button lines up with the input */
.contact-email__form {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  gap: var(--space-sm);
}

.contact-email__form > :first-child {
  flex: 1 1 16rem;
}
</style>
