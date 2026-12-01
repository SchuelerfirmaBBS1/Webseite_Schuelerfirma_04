<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { Pencil, UserPlus } from '@lucide/vue'
import { listRoles, listUsers, type AdminUser, type Role } from '@/api/users'
import { useAuthStore } from '@/stores/auth'
import { useAdminErrors } from '@/components/admin/useAdminErrors'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseSectionHead from '@/components/base/BaseSectionHead.vue'
import BaseTable, { type TableColumn } from '@/components/base/BaseTable.vue'
import UserCreateModal from './UserCreateModal.vue'
import UserEditModal from './UserEditModal.vue'
import { lastLogin, userStatus } from './userFormat'

/** User management: list of all team accounts, create and edit them in modals. */
const auth = useAuthStore()
const { messageFor } = useAdminErrors()

const users = ref<AdminUser[]>([])
const roles = ref<Role[]>([])
const loading = ref(true)
const loadError = ref('')

const createOpen = ref(false)
const editOpen = ref(false)
const editing = ref<AdminUser | null>(null)

const columns: TableColumn[] = [
  { key: 'username', label: 'Benutzername' },
  { key: 'email', label: 'E-Mail' },
  { key: 'role', label: 'Rolle' },
  { key: 'status', label: 'Status' },
  { key: 'lastLogin', label: 'Letzte Anmeldung' },
  { key: 'actions', label: 'Aktionen', hideLabel: true, align: 'end' },
]

const isSelf = (user: AdminUser) => user.userId === auth.user?.userId

async function load() {
  loading.value = true
  loadError.value = ''
  try {
    const [loadedUsers, loadedRoles] = await Promise.all([listUsers(), listRoles()])
    users.value = loadedUsers
    roles.value = loadedRoles
  } catch (error) {
    loadError.value = messageFor(error, 'Die Benutzer konnten nicht geladen werden.') ?? ''
  } finally {
    loading.value = false
  }
}

function edit(user: AdminUser) {
  editing.value = user
  editOpen.value = true
}

function replace(updated: AdminUser) {
  users.value = users.value.map((user) => (user.userId === updated.userId ? updated : user))
}

onMounted(load)
</script>

<template>
  <div class="users-page">
    <BaseSectionHead>
      <BaseHeading eyebrow="Verwaltung" title="Benutzer" :level="1">
        <p>Team-Konten anlegen, Rollen vergeben und Passwörter zurücksetzen. Konten werden nie gelöscht, nur deaktiviert.</p>
      </BaseHeading>
      <template #action>
        <BaseButton :disabled="loading || loadError !== ''" @click="createOpen = true">
          <BaseIcon :icon="UserPlus" />
          Benutzer anlegen
        </BaseButton>
      </template>
    </BaseSectionHead>

    <p v-if="loading" role="status">Lade Benutzer …</p>

    <div v-else-if="loadError" class="users-page__error">
      <BaseNotice tone="error">{{ loadError }}</BaseNotice>
      <BaseButton variant="secondary" size="sm" @click="load">Erneut versuchen</BaseButton>
    </div>

    <BaseTable
      v-else
      :columns="columns"
      :rows="users"
      :row-key="(user) => user.userId"
      caption="Alle Benutzer mit Rolle, Status und letzter Anmeldung"
    >
      <template #cell-username="{ row }">
        <strong>{{ row.username }}</strong>
        <span v-if="isSelf(row)"> (du)</span>
      </template>
      <template #cell-status="{ row }">{{ userStatus(row) }}</template>
      <template #cell-lastLogin="{ row }">{{ lastLogin(row) }}</template>
      <template #cell-actions="{ row }">
        <BaseButton variant="secondary" size="sm" @click="edit(row)">
          <BaseIcon :icon="Pencil" size="sm" />
          Bearbeiten<span class="sr-only">: {{ row.username }}</span>
        </BaseButton>
      </template>
      <template #empty>
        <BaseNotice>Es gibt noch keine Benutzer.</BaseNotice>
      </template>
    </BaseTable>

    <UserCreateModal v-model:open="createOpen" :roles="roles" @created="load" />
    <UserEditModal
      v-model:open="editOpen"
      :user="editing"
      :roles="roles"
      :is-self="editing !== null && isSelf(editing)"
      @updated="replace"
      @changed="load"
    />
  </div>
</template>

<style scoped>
.users-page {
  display: flex;
  flex-direction: column;
  gap: var(--space-lg);
  max-width: var(--container-width);
}

.users-page__error {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-sm);
}
</style>
