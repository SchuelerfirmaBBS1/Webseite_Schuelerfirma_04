<script setup lang="ts">
import { computed, reactive, ref, useId, watch } from 'vue'
import { resetPassword, updateUser, type AdminUser, type Role } from '@/api/users'
import { useAdminErrors } from '@/components/admin/useAdminErrors'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseCheckbox from '@/components/base/BaseCheckbox.vue'
import BaseField from '@/components/base/BaseField.vue'
import BaseInput from '@/components/base/BaseInput.vue'
import BaseModal from '@/components/base/BaseModal.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseSelect from '@/components/base/BaseSelect.vue'
import TemporaryPassword from './TemporaryPassword.vue'
import { formatDateTime, lastLogin, userStatus } from './userFormat'

/**
 * "Bearbeiten": e-mail, role and active state, plus "Passwort zurücksetzen" (footer, with a
 * confirmation step). The own account can only change its e-mail here.
 */
const props = defineProps<{
  user: AdminUser | null
  roles: Role[]
  /** The logged-in user edits themselves: role, active state and password reset are off */
  isSelf: boolean
}>()
const emit = defineEmits<{
  /** The user was saved; the list replaces its row */
  updated: [user: AdminUser]
  /** Something changed that the list should reload (password reset, user gone) */
  changed: []
}>()
const open = defineModel<boolean>('open', { default: false })

const { messageFor } = useAdminErrors()
const formId = useId()

const form = reactive({ email: '', roleId: '', isActive: true })
const errors = reactive({ email: '', roleId: '' })
const formError = ref('')
const saving = ref(false)

const confirmingReset = ref(false)
const working = ref(false)
const actionMessage = ref('')
const actionError = ref('')
const newPassword = ref('')

const roleOptions = computed(() =>
  props.roles.map((role) => ({ value: String(role.roleId), label: role.name })),
)

// Load the user into the form on every opening
watch(open, (isOpen) => {
  if (!isOpen || !props.user) return
  form.email = props.user.email
  form.roleId = String(props.user.roleId)
  form.isActive = props.user.isActive
  errors.email = ''
  errors.roleId = ''
  formError.value = ''
  confirmingReset.value = false
  actionMessage.value = ''
  actionError.value = ''
  newPassword.value = ''
})

async function save() {
  if (!props.user) return
  errors.email = ''
  errors.roleId = ''
  formError.value = ''
  saving.value = true
  try {
    const result = await updateUser(props.user.userId, {
      email: form.email.trim(),
      roleId: Number(form.roleId),
      isActive: form.isActive,
    })
    if (result.ok) {
      emit('updated', result.value)
      open.value = false
      return
    }
    if (result.reason === 'invalid') {
      errors.email = result.errors.email?.join(' ') ?? ''
      errors.roleId = result.errors.roleId?.join(' ') ?? ''
      formError.value = errors.email || errors.roleId ? '' : 'Bitte prüfe deine Eingaben.'
    } else if (result.reason === 'conflict') {
      formError.value = result.message
    } else {
      formError.value = 'Diesen Benutzer gibt es nicht mehr. Die Liste wurde neu geladen.'
      emit('changed')
    }
  } catch (error) {
    formError.value = messageFor(error, 'Speichern zurzeit nicht möglich. Bitte später erneut versuchen.') ?? ''
  } finally {
    saving.value = false
  }
}

function sessionsText(count: number): string {
  if (count === 0) return 'Es war keine Sitzung aktiv.'
  return count === 1 ? '1 Sitzung wurde beendet.' : `${count} Sitzungen wurden beendet.`
}

async function confirmReset() {
  if (!props.user) return
  actionMessage.value = ''
  actionError.value = ''
  working.value = true
  try {
    const result = await resetPassword(props.user.userId)
    if (result.ok) {
      newPassword.value = result.value.temporaryPassword
      actionMessage.value = sessionsText(result.value.endedSessions)
      emit('changed')
    } else {
      actionError.value = result.reason === 'conflict' ? result.message : 'Zurücksetzen nicht möglich.'
    }
    confirmingReset.value = false
  } catch (error) {
    actionError.value = messageFor(error, 'Das ist zurzeit nicht möglich. Bitte später erneut versuchen.') ?? ''
  } finally {
    working.value = false
  }
}
</script>

<template>
  <BaseModal
    v-model:open="open"
    eyebrow="Benutzer bearbeiten"
    size="lg"
    :title="user?.username ?? ''"
    :persistent="newPassword !== ''"
  >
    <!-- After a reset only the new password counts: shown alone, so it is not below the fold -->
    <div v-if="user && newPassword" class="user-edit">
      <TemporaryPassword :username="user.username" :password="newPassword" />
      <BaseNotice v-if="actionMessage">{{ actionMessage }}</BaseNotice>
    </div>

    <div v-else-if="user" class="user-edit">
      <dl class="user-edit__facts">
        <div>
          <dt>Status</dt>
          <dd>{{ userStatus(user) }}</dd>
        </div>
        <div>
          <dt>Angelegt</dt>
          <dd>{{ formatDateTime(user.createdAt) }}</dd>
        </div>
        <div>
          <dt>Letzte Anmeldung</dt>
          <dd>{{ lastLogin(user) }}</dd>
        </div>
      </dl>

      <form :id="formId" class="user-edit__form" @submit.prevent="save">
        <BaseField label="E-Mail" required :error="errors.email">
          <BaseInput v-model="form.email" type="email" autocomplete="off" />
        </BaseField>

        <BaseField label="Rolle" required :error="errors.roleId">
          <BaseSelect v-model="form.roleId" :options="roleOptions" :disabled="isSelf" />
        </BaseField>

        <BaseCheckbox v-model="form.isActive" :disabled="isSelf">Konto aktiv (kann sich anmelden)</BaseCheckbox>

        <p v-if="!isSelf" class="user-edit__hint">
          Eine neue Rolle oder das Deaktivieren meldet {{ user.username }} auf allen Geräten ab.
        </p>

        <BaseNotice v-if="formError" tone="error">{{ formError }}</BaseNotice>
      </form>

      <div v-if="confirmingReset" class="user-edit__confirm">
        <p>
          {{ user.username }} bekommt ein neues vorläufiges Passwort und wird auf allen Geräten
          abgemeldet. Eine Sperre nach Fehlversuchen wird aufgehoben.
        </p>
        <div class="user-edit__buttons">
          <!-- Secondary: "Speichern" is the one primary button of the modal -->
          <BaseButton variant="secondary" size="sm" :loading="working" @click="confirmReset">
            Ja, Passwort zurücksetzen
          </BaseButton>
          <BaseButton variant="text" size="sm" :disabled="working" @click="confirmingReset = false">
            Nicht zurücksetzen
          </BaseButton>
        </div>
      </div>

      <BaseNotice v-if="actionError" tone="error">{{ actionError }}</BaseNotice>
    </div>

    <template #actions>
      <BaseButton v-if="newPassword" @click="open = false">Fertig</BaseButton>
      <template v-else>
        <!-- Own account: the backend refuses a reset, the own password is changed on its own page -->
        <BaseButton v-if="isSelf" variant="secondary" :to="{ name: 'admin-change-password' }">
          Passwort ändern
        </BaseButton>
        <BaseButton
          v-else
          variant="secondary"
          :disabled="saving || confirmingReset"
          @click="confirmingReset = true"
        >
          Passwort zurücksetzen
        </BaseButton>
        <BaseButton variant="secondary" :disabled="saving" @click="open = false">Abbrechen</BaseButton>
        <BaseButton type="submit" :form="formId" :loading="saving">Speichern</BaseButton>
      </template>
    </template>
  </BaseModal>
</template>

<style scoped>
.user-edit,
.user-edit__form {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
}

.user-edit__facts {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(9rem, 100%), 1fr));
  gap: var(--space-sm);
  margin: 0;
  font-size: var(--text-sm);
}

.user-edit__facts dt {
  font-weight: var(--weight-bold);
}

.user-edit__facts dd {
  margin: 0;
}

.user-edit__hint {
  font-size: var(--text-sm);
}

.user-edit__confirm {
  padding-top: var(--space-md);
  border-top: var(--border);
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
  font-size: var(--text-sm);
}

.user-edit__buttons {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-sm);
}
</style>
