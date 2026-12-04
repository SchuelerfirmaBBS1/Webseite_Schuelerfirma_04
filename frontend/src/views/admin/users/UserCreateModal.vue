<script setup lang="ts">
import { computed, reactive, ref, useId, watch } from 'vue'
import { createUser, type AdminUser, type Role } from '@/api/users'
import { useAdminErrors } from '@/components/admin/useAdminErrors'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseField from '@/components/base/BaseField.vue'
import BaseInput from '@/components/base/BaseInput.vue'
import BaseModal from '@/components/base/BaseModal.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseSelect from '@/components/base/BaseSelect.vue'
import TemporaryPassword from './TemporaryPassword.vue'

/** "Benutzer anlegen": form, then the temporary password of the new user (shown once). */
const props = defineProps<{ roles: Role[] }>()
const emit = defineEmits<{ created: [user: AdminUser] }>()
const open = defineModel<boolean>('open', { default: false })

const { messageFor } = useAdminErrors()
const formId = useId()

const form = reactive({ username: '', email: '', roleId: '' })
const errors = reactive({ username: '', email: '', roleId: '' })
const formError = ref('')
const submitting = ref(false)
const created = ref<{ username: string; password: string } | null>(null)

const roleOptions = computed(() =>
  props.roles.map((role) => ({ value: String(role.roleId), label: role.name })),
)

// Fresh form on every opening; preselect the role "User" (least rights), if it exists
watch(open, (isOpen) => {
  if (!isOpen) return
  form.username = ''
  form.email = ''
  form.roleId = String(props.roles.find((role) => role.name === 'User')?.roleId ?? '')
  clearErrors()
  created.value = null
})

function clearErrors() {
  errors.username = ''
  errors.email = ''
  errors.roleId = ''
  formError.value = ''
}

async function submit() {
  clearErrors()
  submitting.value = true
  try {
    const result = await createUser({
      username: form.username.trim(),
      email: form.email.trim(),
      roleId: Number(form.roleId),
    })
    if (result.ok) {
      created.value = { username: result.value.user.username, password: result.value.temporaryPassword }
      emit('created', result.value.user)
      return
    }
    if (result.reason === 'invalid') {
      errors.username = result.errors.username?.join(' ') ?? ''
      errors.email = result.errors.email?.join(' ') ?? ''
      errors.roleId = result.errors.roleId?.join(' ') ?? ''
      if (!errors.username && !errors.email && !errors.roleId) {
        formError.value = 'Bitte prüfe deine Eingaben.'
      }
    } else if (result.reason === 'conflict') {
      formError.value = result.message
    } else {
      formError.value = 'Der Benutzer konnte nicht angelegt werden.'
    }
  } catch (error) {
    formError.value = messageFor(error, 'Der Benutzer konnte zurzeit nicht angelegt werden.') ?? ''
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <BaseModal
    v-model:open="open"
    eyebrow="Benutzer"
    :title="created ? 'Benutzer angelegt' : 'Benutzer anlegen'"
    :persistent="created !== null"
  >
    <TemporaryPassword v-if="created" :username="created.username" :password="created.password" />

    <form v-else :id="formId" class="user-form" @submit.prevent="submit">
      <BaseField label="Benutzername" required :error="errors.username">
        <BaseInput
          v-model="form.username"
          autocomplete="off"
          autocapitalize="none"
          spellcheck="false"
          minlength="3"
          maxlength="32"
          pattern="[a-z0-9._\-]+"
        />
      </BaseField>

      <BaseField label="E-Mail" required :error="errors.email">
        <BaseInput v-model="form.email" type="email" autocomplete="off" />
      </BaseField>

      <BaseField label="Rolle" required :error="errors.roleId">
        <BaseSelect v-model="form.roleId" :options="roleOptions" placeholder="Bitte wählen" />
      </BaseField>

      <BaseNotice v-if="formError" tone="error">{{ formError }}</BaseNotice>
    </form>

    <template #actions>
      <BaseButton v-if="created" @click="open = false">Fertig</BaseButton>
      <template v-else>
        <BaseButton variant="secondary" :disabled="submitting" @click="open = false">Abbrechen</BaseButton>
        <BaseButton type="submit" :form="formId" :loading="submitting">Anlegen</BaseButton>
      </template>
    </template>
  </BaseModal>
</template>

<style scoped>
.user-form {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
}
</style>
