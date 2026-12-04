<script setup lang="ts">
import { computed } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { visibleAreas } from '@/components/admin/adminAreas'
import BaseCard from '@/components/base/BaseCard.vue'
import BaseCardGrid from '@/components/base/BaseCardGrid.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseInfoCard from '@/components/base/BaseInfoCard.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseSticker from '@/components/base/BaseSticker.vue'

/** Start page of the admin area: greeting, own account and one tile per area the user may use. */
const auth = useAuthStore()
const areas = computed(() => visibleAreas(auth.can))
</script>

<template>
  <div class="admin-dashboard">
    <div class="admin-dashboard__head">
      <BaseHeading eyebrow="Übersicht" title="Hallo," :highlight="`${auth.user?.username ?? ''}.`" :level="1">
        <p>Hier findest du alle Bereiche, die du verwalten darfst.</p>
      </BaseHeading>

      <BaseInfoCard label="Dein Konto">
        {{ auth.user?.role }}
        <template #detail>{{ auth.user?.email }}</template>
      </BaseInfoCard>
    </div>

    <BaseCardGrid v-if="areas.length" as="ul">
      <li v-for="area in areas" :key="area.id">
        <BaseCard :title="area.title" :icon="area.icon" :to="area.to" :level="2" compact>
          <p>{{ area.description }}</p>
          <template v-if="!area.to" #footer>
            <BaseSticker tone="cream">Kommt bald</BaseSticker>
          </template>
        </BaseCard>
      </li>
    </BaseCardGrid>

    <BaseNotice v-else>
      Für dein Konto ist noch kein Bereich freigeschaltet. Bitte wende dich an eine Person mit
      Admin-Rechten.
    </BaseNotice>
  </div>
</template>

<style scoped>
.admin-dashboard {
  display: flex;
  flex-direction: column;
  gap: var(--space-lg);
  max-width: var(--container-width);
}

/* Greeting and account side by side from 64rem own width */
.admin-dashboard__head {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: var(--space-md);
}
</style>
