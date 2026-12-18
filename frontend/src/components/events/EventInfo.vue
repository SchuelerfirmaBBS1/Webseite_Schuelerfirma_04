<script setup lang="ts">
import type { PublicEvent } from '@/api/events'
import BaseDateSticker from '@/components/base/BaseDateSticker.vue'
import EventMeta from './EventMeta.vue'

/**
 * The full information of an event for the `info` slot of BaseLightbox: date sticker, name,
 * when and where, and the whole description (the polaroid card cuts it after three lines).
 */
defineProps<{
  event: Pick<PublicEvent, 'name' | 'description' | 'location' | 'startDate' | 'startTime' | 'endDate' | 'endTime'>
}>()
</script>

<template>
  <div class="event-info">
    <BaseDateSticker :date="event.startDate" />
    <h2 class="event-info__title">{{ event.name }}</h2>
    <EventMeta :event="event" />
    <p v-if="event.description" class="event-info__description">{{ event.description }}</p>
  </div>
</template>

<style scoped>
.event-info {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-sm);
}

.event-info__title {
  font-size: var(--text-xl);
}

/* Line breaks the team typed stay */
.event-info__description {
  white-space: pre-line;
}
</style>
