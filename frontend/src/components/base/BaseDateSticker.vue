<script setup lang="ts">
import { computed } from 'vue'
import { parseLocalDate } from '@/utils/eventDates'
import BaseSticker from './BaseSticker.vue'

/**
 * Date as a cream sticker: day big, short month small (always cream, user 2026-12-17).
 * Used on BasePolaroid and in the event info of the lightbox, so both look the same.
 */
const props = withDefaults(
  defineProps<{
    /** ISO date ("2026-12-17") */
    date: string
    tilt?: 'left' | 'right'
  }>(),
  { tilt: 'left' },
)

const MONTHS = ['Jan', 'Feb', 'Mär', 'Apr', 'Mai', 'Jun', 'Jul', 'Aug', 'Sep', 'Okt', 'Nov', 'Dez']
const day = computed(() => parseLocalDate(props.date))
</script>

<template>
  <time :datetime="date" class="base-date-sticker">
    <BaseSticker tone="cream" :tilt="tilt" class="base-date-sticker__face">
      <span class="base-date-sticker__day">{{ day.getDate() }}</span>
      <!-- Leading space: screen readers read "7 Dez", not "7Dez"; it collapses in the column -->
      <span class="base-date-sticker__month">{{ ` ${MONTHS[day.getMonth()]}` }}</span>
    </BaseSticker>
  </time>
</template>

<style scoped>
.base-date-sticker {
  display: inline-block;
}

.base-date-sticker__face {
  display: inline-flex;
  flex-direction: column;
  align-items: center;
  min-width: 3.5rem;
  line-height: 1;
}

/* Body font: Georgia's old-style digits would hang below the line */
.base-date-sticker__day {
  font-family: var(--font-body), sans-serif;
  font-size: var(--text-xl);
}

.base-date-sticker__month {
  font-family: var(--font-body), sans-serif;
  font-size: var(--text-xs);
  letter-spacing: var(--tracking-label);
  text-transform: uppercase;
}
</style>
