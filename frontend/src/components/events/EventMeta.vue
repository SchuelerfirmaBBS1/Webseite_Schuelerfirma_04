<script setup lang="ts">
import { computed } from 'vue'
import { Clock, MapPin } from '@lucide/vue'
import type { PublicEvent } from '@/api/events'
import { formatEventWhen } from '@/utils/eventDates'
import BaseIcon from '@/components/base/BaseIcon.vue'

/**
 * When and where of an event, one line each with its icon: a multi-day event as one span
 * (each time after its day), a one-day event with its times, no time line for an all-day event.
 * Text colour follows the surface (currentColor), so it works on cards and on the dark lightbox.
 */
const props = defineProps<{
  event: Pick<PublicEvent, 'startDate' | 'startTime' | 'endDate' | 'endTime' | 'location'>
}>()

const multiDay = computed(() => props.event.endDate !== null && props.event.endDate !== props.event.startDate)
</script>

<template>
  <div class="event-meta">
    <p v-if="multiDay" class="event-meta__line">
      <BaseIcon :icon="Clock" size="sm" class="event-meta__icon" />
      <span>{{ formatEventWhen(event) }}</span>
    </p>
    <p v-else-if="event.startTime" class="event-meta__line">
      <BaseIcon :icon="Clock" size="sm" class="event-meta__icon" />
      <span>{{ event.startTime }}<template v-if="event.endTime"> – {{ event.endTime }}</template> Uhr</span>
    </p>
    <p class="event-meta__line">
      <BaseIcon :icon="MapPin" size="sm" class="event-meta__icon" />
      <span>{{ event.location }}</span>
    </p>
  </div>
</template>

<style scoped>
.event-meta {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  font-size: var(--text-sm);
}

.event-meta__line {
  display: flex;
  align-items: flex-start;
  gap: var(--space-xs);
}

.event-meta__icon {
  flex-shrink: 0;
  margin-top: 0.15em;
}
</style>
