<script setup lang="ts">
import { computed } from 'vue'
import { Clock, MapPin } from '@lucide/vue'
import BaseIcon from './BaseIcon.vue'
import type { PublicEvent } from '@/api/events'
import { parseLocalDate } from '@/utils/eventDates'

/**
 * Events as a list with a large date and lines between the rows. Date and details are
 * stacked on phones, side by side once the list is 48rem wide (container query).
 * Shows the `empty` slot when there are no events. Works on light and dark sections:
 * lines and the day follow the surface (--color-line, --color-highlight).
 */
const props = withDefaults(
  defineProps<{
    /** Events as the API sends them, e.g. from listPublicEvents('upcoming') */
    events: Pick<PublicEvent, 'id' | 'name' | 'description' | 'location' | 'startDate' | 'startTime' | 'endTime'>[]
    /** Heading level of the event names inside the page outline */
    level?: 2 | 3 | 4
  }>(),
  { level: 3 },
)

const monthFormat = new Intl.DateTimeFormat('de-DE', { month: 'long' })
const weekdayFormat = new Intl.DateTimeFormat('de-DE', { weekday: 'long' })

const rows = computed(() =>
  props.events.map((event) => {
    const date = parseLocalDate(event.startDate)
    return {
      ...event,
      day: date.getDate(),
      month: monthFormat.format(date),
      weekday: weekdayFormat.format(date),
    }
  }),
)
</script>

<template>
  <div class="base-event-list">
    <ol v-if="rows.length > 0" class="base-event-list__list">
      <li v-for="event in rows" :key="event.id" class="base-event-list__row">
        <time :datetime="event.startDate" class="base-event-list__date">
          <span class="base-event-list__day">{{ event.day }}.</span>
          <span class="base-event-list__month">{{ event.month }}</span>
          <span class="base-event-list__weekday">{{ event.weekday }}</span>
        </time>
        <div>
          <component :is="`h${level}`" class="base-event-list__name">{{ event.name }}</component>
          <p class="base-event-list__meta">
            <span v-if="event.startTime" class="base-event-list__meta-item">
              <BaseIcon :icon="Clock" size="sm" />
              {{ event.startTime }}<template v-if="event.endTime"> bis {{ event.endTime }}</template> Uhr
            </span>
            <span class="base-event-list__meta-item">
              <BaseIcon :icon="MapPin" size="sm" />
              {{ event.location }}
            </span>
          </p>
          <p v-if="event.description" class="base-event-list__description">{{ event.description }}</p>
        </div>
      </li>
    </ol>
    <div v-else class="base-event-list__empty">
      <slot name="empty" />
    </div>
  </div>
</template>

<style scoped>
/* The outer element is the container; a container cannot query its own size */
.base-event-list {
  container-type: inline-size;
}

.base-event-list__list {
  margin: 0;
  padding: 0;
  list-style: none;
  border-bottom: var(--border);
  border-bottom-color: var(--color-line);
}

.base-event-list__row {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: var(--space-xs);
  padding: var(--space-md) 0;
  border-top: var(--border);
  border-top-color: var(--color-line);
}

.base-event-list__date {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  column-gap: var(--space-xs);
}

.base-event-list__day {
  color: var(--color-highlight);
  font-family: var(--font-display), serif;
  font-size: var(--text-xl);
  font-weight: var(--weight-heading);
  line-height: var(--leading-heading);
}

.base-event-list__month {
  font-family: var(--font-display), serif;
  font-size: var(--text-lg);
  font-weight: var(--weight-heading);
}

.base-event-list__weekday {
  font-size: var(--text-sm);
}

.base-event-list__name {
  font-size: var(--text-lg);
}

.base-event-list__meta {
  display: flex;
  flex-wrap: wrap;
  column-gap: var(--space-md);
  margin-top: var(--space-xs);
  font-size: var(--text-sm);
}

.base-event-list__description {
  margin-top: var(--space-xs);
}

.base-event-list__meta-item {
  display: inline-flex;
  align-items: center;
  gap: var(--space-xs);
}

@container (min-width: 48rem) {
  .base-event-list__row {
    grid-template-columns: 16rem minmax(0, 1fr);
    align-items: center;
    gap: var(--space-lg);
  }
}
</style>
