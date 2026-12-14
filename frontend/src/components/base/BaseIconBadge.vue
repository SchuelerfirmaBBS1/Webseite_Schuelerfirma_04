<script setup lang="ts">
import type { LucideIcon } from '@lucide/vue'
import BaseIcon from './BaseIcon.vue'

/**
 * A Lucide icon on a filled shape, e.g. to mark a category or the kind of an info card.
 * Purely decorative (the icon is aria-hidden); the text next to it carries the meaning.
 */
withDefaults(
  defineProps<{
    /** Imported Lucide component */
    icon: LucideIcon
    /** blue: white icon on blue; cream: blue icon on cream (for white surfaces) */
    tone?: 'blue' | 'cream'
    /** round: circle; blob: the organic blob outline of the design system */
    shape?: 'round' | 'blob'
    /** md 3rem (icon 20px), lg 4rem (icon 24px) */
    size?: 'md' | 'lg'
  }>(),
  { tone: 'blue', shape: 'round', size: 'md' },
)
</script>

<template>
  <span
    class="base-icon-badge"
    :class="{
      'base-icon-badge--cream': tone === 'cream',
      'base-icon-badge--blob': shape === 'blob',
      'base-icon-badge--lg': size === 'lg',
    }"
  >
    <BaseIcon :icon="icon" :size="size === 'lg' ? 'lg' : 'md'" />
  </span>
</template>

<style scoped>
.base-icon-badge {
  display: inline-grid;
  flex: none;
  place-items: center;
  width: calc(var(--space-md) * 2);
  aspect-ratio: 1;
  border-radius: var(--radius-pill);
  background: var(--color-blue);
  color: var(--color-white);
}

.base-icon-badge--cream {
  background: var(--color-cream);
  color: var(--color-blue);
}

.base-icon-badge--blob {
  border-radius: var(--radius-blob);
}

.base-icon-badge--lg {
  width: calc(var(--space-sm) * 4);
}
</style>
