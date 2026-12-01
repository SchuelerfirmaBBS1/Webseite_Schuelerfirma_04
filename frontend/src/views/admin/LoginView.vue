<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore, type LoginNotice } from '@/stores/auth'
import type { LoginRequest } from '@/api/auth'
import AdminAuthLayout from '@/components/admin/AdminAuthLayout.vue'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseField from '@/components/base/BaseField.vue'
import BaseInput from '@/components/base/BaseInput.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import { rateLimitMessage } from './messages'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const noticeTexts: Record<LoginNotice, string> = {
  'password-changed': 'Passwort geändert. Bitte melde dich mit dem neuen Passwort an.',
  'account-locked':
    'Zu viele Fehlversuche: Dein Konto ist vorübergehend gesperrt und alle Anmeldungen wurden beendet. Bitte versuche es später erneut.',
  'session-ended': 'Deine Anmeldung ist abgelaufen. Bitte melde dich erneut an.',
}

const pendingNotice = auth.takeNotice()
const notice = ref(pendingNotice ? noticeTexts[pendingNotice] : '')

const form = reactive<LoginRequest>({ username: '', password: '' })
const error = ref('')
const submitting = ref(false)

// Only follow redirects within this site, so a crafted link can't send users elsewhere after login
function redirectTarget(): string {
  const redirect = route.query.redirect
  if (typeof redirect === 'string' && redirect.startsWith('/') && !redirect.startsWith('//')) {
    return redirect
  }
  return '/admin'
}

// The router does not wait for the session check on this page (an unreachable backend would block
// the navigation), so the check runs here: whoever is still logged in moves on to the admin area
onMounted(async () => {
  if (auth.loaded) {
    return
  }
  try {
    await auth.loadUser()
  } catch {
    return // Backend unreachable: stay here, submitting shows the error
  }
  if (auth.isLoggedIn && !submitting.value) {
    await router.replace(redirectTarget())
  }
})

async function submit() {
  error.value = ''
  notice.value = ''
  submitting.value = true
  try {
    const result = await auth.login(form)
    if (result.ok) {
      // The router guard sends users with a temporary password to the change-password page
      await router.push(redirectTarget())
      return
    }
    error.value =
      result.reason === 'rate-limited'
        ? rateLimitMessage(result.retryAfter)
        : 'Benutzername oder Passwort ist falsch.'
  } catch {
    error.value = 'Anmeldung zurzeit nicht möglich. Bitte später erneut versuchen.'
  } finally {
    form.password = ''
    submitting.value = false
  }
}
</script>

<template>
  <AdminAuthLayout title="Team-" highlight="Anmeldung.">
    <template #lead>
      <p>Dieser Bereich ist nur für das Team der Schülerfirma.</p>
    </template>

    <form class="login-form" @submit.prevent="submit">
      <BaseNotice v-if="notice">{{ notice }}</BaseNotice>

      <BaseField label="Benutzername" required>
        <BaseInput v-model="form.username" autocomplete="username" autocapitalize="none" spellcheck="false" />
      </BaseField>

      <BaseField label="Passwort" required>
        <BaseInput v-model="form.password" type="password" autocomplete="current-password" />
      </BaseField>

      <BaseNotice v-if="error" tone="error">{{ error }}</BaseNotice>

      <BaseButton type="submit" :loading="submitting" class="login-form__submit">
        Anmelden
      </BaseButton>
    </form>
  </AdminAuthLayout>
</template>

<style scoped>
.login-form {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
}

.login-form__submit {
  align-self: flex-start;
}
</style>
