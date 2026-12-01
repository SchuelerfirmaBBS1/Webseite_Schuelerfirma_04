<script setup lang="ts">
import type { LucideIcon } from '@lucide/vue'
import BaseButton from './BaseButton.vue'
import BaseIconBadge from './BaseIconBadge.vue'

/** One entry of the list */
export interface FeatureItem {
  /** Imported Lucide component */
  icon: LucideIcon
  title: string
  /** One or two short sentences */
  text: string
  /** Optional link (anchor or URL) with its label; the label names the target */
  href?: string
  linkLabel?: string
}

/**
 * Short index of equal items (e.g. the three areas of the company): icon badge on a cream
 * blob, title, one or two sentences and an optional text link. Stacked on phones,
 * side by side once the list itself is 48rem wide (container query).
 */
withDefaults(
  defineProps<{
    items: FeatureItem[]
    /** Heading level of the item titles inside the page outline */
    level?: 2 | 3 | 4
  }>(),
  { level: 3 },
)
</script>

<template>
  <div class="base-feature-list">
    <ul class="base-feature-list__grid">
      <li v-for="item in items" :key="item.title" class="base-feature-list__item">
        <BaseIconBadge :icon="item.icon" tone="cream" shape="blob" size="lg" />
        <component :is="`h${level}`" class="base-feature-list__title">{{ item.title }}</component>
        <p>{{ item.text }}</p>
        <BaseButton v-if="item.href && item.linkLabel" variant="text" size="sm" :href="item.href" arrow>
          {{ item.linkLabel }}
        </BaseButton>
      </li>
    </ul>
  </div>
</template>

<style scoped>
/* The outer element is the container; a container cannot query its own size */
.base-feature-list {
  container-type: inline-size;
}

.base-feature-list__grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: var(--space-lg);
  margin: 0;
  padding: 0;
  list-style: none;
}

.base-feature-list__item {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-xs);
}

.base-feature-list__title {
  margin-top: var(--space-xs);
  font-size: var(--text-lg);
}

@container (min-width: 48rem) {
  .base-feature-list__grid {
    grid-auto-columns: minmax(0, 1fr);
    grid-auto-flow: column;
    gap: var(--space-xl);
  }
}
</style>
