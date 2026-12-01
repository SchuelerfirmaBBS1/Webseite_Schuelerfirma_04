<script setup lang="ts">
import { computed, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import AdminAuthLayout from '@/components/admin/AdminAuthLayout.vue'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseField from '@/components/base/BaseField.vue'
import BaseInput from '@/components/base/BaseInput.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import { rateLimitMessage } from './messages'

const auth = useAuthStore()
const router = useRouter()

// Whether the user came here with a temporary password (forced) or of their own accord
const forced = computed(() => auth.mustChangePassword)

const form = reactive({ currentPassword: '', newPassword: '', repeatPassword: '' })
const errors = reactive({ currentPassword: '', newPassword: '', repeatPassword: '' })
const formError = ref('')
const submitting = ref(false)
const leaving = ref(false)

// Mirrors the backend defaults (Auth:Password:*); the backend's own messages appear at the field
const policyHint =
  'Mindestens 12 Zeichen mit Groß- und Kleinbuchstaben, einer Ziffer und einem Sonderzeichen.'

function clearErrors() {
  errors.currentPassword = ''
  errors.newPassword = ''
  errors.repeatPassword = ''
  formError.value = ''
}

async function submit() {
  clearErrors()
  if (form.newPassword !== form.repeatPassword) {
    errors.repeatPassword = 'Die beiden neuen Passwörter stimmen nicht überein.'
    return
  }

  submitting.value = true
  try {
    const result = await auth.changePassword({
      currentPassword: form.currentPassword,
      newPassword: form.newPassword,
    })

    if (result.ok || result.reason === 'session-ended') {
      // The backend ended all sessions; the login page shows why (notice in the store)
      await router.push({ name: 'admin-login' })
      return
    }
    if (result.reason === 'rate-limited') {
      formError.value = rateLimitMessage(result.retryAfter)
      return
    }

    errors.currentPassword = result.errors.currentPassword.join(' ')
    errors.newPassword = result.errors.newPassword.join(' ')
    if (!errors.currentPassword && !errors.newPassword) {
      formError.value = 'Bitte prüfe deine Eingaben.'
    }
  } catch {
    formError.value = 'Das Passwort konnte zurzeit nicht geändert werden. Bitte später erneut versuchen.'
  } finally {
    form.currentPassword = ''
    form.newPassword = ''
    form.repeatPassword = ''
    submitting.value = false
  }
}

async function logout() {
  leaving.value = true
  try {
    await auth.logout()
    await router.push({ name: 'admin-login' })
  } catch {
    formError.value = 'Abmelden zurzeit nicht möglich. Bitte später erneut versuchen.'
  } finally {
    leaving.value = false
  }
}
</script>

<template>
  <AdminAuthLayout title="Passwort" highlight="ändern." eyebrow="Dein Konto" embedded>
    <template #lead>
      <p v-if="forced">
        Du hast dich mit einem vorläufigen Passwort angemeldet. Lege jetzt ein eigenes Passwort fest,
        bevor du weiterarbeitest.
      </p>
      <p>Danach wirst du auf allen Geräten abgemeldet und meldest dich mit dem neuen Passwort neu an.</p>
    </template>

    <form class="password-form" @submit.prevent="submit">
      <BaseField label="Aktuelles Passwort" required :error="errors.currentPassword">
        <BaseInput v-model="form.currentPassword" type="password" autocomplete="current-password" />
      </BaseField>

      <BaseField label="Neues Passwort" required :hint="policyHint" :error="errors.newPassword">
        <BaseInput v-model="form.newPassword" type="password" autocomplete="new-password" />
      </BaseField>

      <BaseField label="Neues Passwort wiederholen" required :error="errors.repeatPassword">
        <BaseInput v-model="form.repeatPassword" type="password" autocomplete="new-password" />
      </BaseField>

      <BaseNotice v-if="formError" tone="error">{{ formError }}</BaseNotice>

      <div class="password-form__actions">
        <BaseButton type="submit" :loading="submitting" :disabled="leaving">
          Passwort ändern
        </BaseButton>
        <BaseButton v-if="forced" variant="secondary" :loading="leaving" :disabled="submitting" @click="logout">
          Abmelden
        </BaseButton>
        <BaseButton v-else variant="secondary" :to="{ name: 'admin' }">Abbrechen</BaseButton>
      </div>
    </form>
  </AdminAuthLayout>
</template>

<style scoped>
.password-form {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
}

.password-form__actions {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-sm);
}
</style>
