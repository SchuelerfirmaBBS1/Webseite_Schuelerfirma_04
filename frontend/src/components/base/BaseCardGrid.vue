<script setup lang="ts">
/**
 * Grid for cards of equal height: stacked on phones, side by side once the grid itself
 * is 48rem wide (container query). Children are the grid items; use as="ul"/"ol" with
 * <li> children for lists (each card then fills its li). Give an item `grid-column: 1 / -1`
 * from the page to let it span the whole row.
 */
withDefaults(
  defineProps<{
    /** Fixed columns from 48rem on; auto: as many 16rem columns as fit */
    columns?: 'auto' | 2 | 3
    /** Rendered element */
    as?: 'div' | 'ul' | 'ol'
  }>(),
  { columns: 'auto', as: 'div' },
)
</script>

<template>
  <div class="base-card-grid">
    <component
      :is="as"
      class="base-card-grid__grid"
      :class="{
        'base-card-grid__grid--auto': columns === 'auto',
        'base-card-grid__grid--2': columns === 2,
        'base-card-grid__grid--3': columns === 3,
      }"
    >
      <slot />
    </component>
  </div>
</template>

<style scoped>
/* The outer element is the container; a container cannot query its own size */
.base-card-grid {
  container-type: inline-size;
}

.base-card-grid__grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: var(--space-lg);
  margin: 0;
  padding: 0;
  list-style: none;
}

/* List items stretch, and the card inside fills them, so all cards share one height */
.base-card-grid__grid > :deep(li) {
  display: flex;
}

.base-card-grid__grid > :deep(li > *) {
  flex: 1;
}

.base-card-grid__grid--auto {
  grid-template-columns: repeat(auto-fit, minmax(min(16rem, 100%), 1fr));
}

@container (min-width: 48rem) {
  .base-card-grid__grid--2 {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .base-card-grid__grid--3 {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}
</style>
