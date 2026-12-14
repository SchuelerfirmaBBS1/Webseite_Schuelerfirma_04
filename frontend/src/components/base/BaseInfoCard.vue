<script setup lang="ts">
import type { LucideIcon } from '@lucide/vue'
import BaseIconBadge from './BaseIconBadge.vue'

/**
 * Small white card for one key fact, e.g. the next sales stand: an uppercase label,
 * the fact itself in the heading font (default slot, can hold a <time>) and an optional
 * detail line (slot `detail`). The icon badge only shows from tablet width, so the fact
 * keeps the room on phones. Slot `media` (e.g. a map) spans the whole card below the fact; with it the
 * card becomes a block that takes the width its parent gives it.
 */
withDefaults(
  defineProps<{
    /** Short uppercase label above the fact, e.g. "Nächster Stand" */
    label: string
    /** Optional Lucide icon shown in a blue badge */
    icon?: LucideIcon
    /** Rendered element; p inside running content, div when it holds block content */
    as?: 'div' | 'p'
  }>(),
  { as: 'div' },
)
</script>

<template>
  <component :is="as" class="base-info-card" :class="{ 'base-info-card--media': $slots.media }">
    <span v-if="icon" class="base-info-card__icon">
      <BaseIconBadge :icon="icon" />
    </span>
    <span class="base-info-card__body">
      <span class="base-info-card__label">{{ label }}</span>
      <span class="base-info-card__value"><slot /></span>
      <span v-if="$slots.detail" class="base-info-card__detail"><slot name="detail" /></span>
    </span>
    <span v-if="$slots.media" class="base-info-card__media"><slot name="media" /></span>
  </component>
</template>

<style scoped>
.base-info-card {
  display: inline-flex;
  align-items: center;
  gap: var(--space-sm);
  margin: 0;
  padding: var(--space-sm) var(--space-md);
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
  color: var(--color-ink);
}

.base-info-card--media {
  display: flex;
  flex-wrap: wrap;
  padding-bottom: var(--space-md);
}

.base-info-card__icon {
  display: none;
}

.base-info-card__media {
  display: block;
  flex-basis: 100%;
}

.base-info-card__body,
.base-info-card__label,
.base-info-card__value,
.base-info-card__detail {
  display: block;
}

.base-info-card__label {
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
  text-transform: uppercase;
}

.base-info-card__value {
  font-family: var(--font-display), serif;
  font-size: var(--text-lg);
  font-weight: var(--weight-heading);
  line-height: var(--leading-heading);
}

.base-info-card__detail {
  font-size: var(--text-sm);
}

@media (min-width: 48rem) {
  .base-info-card__icon {
    display: block;
  }
}
</style>
