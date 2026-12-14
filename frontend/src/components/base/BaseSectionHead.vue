<script setup lang="ts">
/**
 * Head of a section with an action beside it: the heading (default slot, usually a
 * BaseHeading) on the left, a button (slot `action`, e.g. "Alle Termine") on the right,
 * bottom-aligned. Stacked on phones, side by side once it is 48rem wide (container query).
 */
</script>

<template>
  <div class="base-section-head">
    <div class="base-section-head__row">
      <div class="base-section-head__heading">
        <slot />
      </div>
      <div v-if="$slots.action" class="base-section-head__action">
        <slot name="action" />
      </div>
    </div>
  </div>
</template>

<style scoped>
/* The outer element is the container; a container cannot query its own size */
.base-section-head {
  container-type: inline-size;
}

.base-section-head__row {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-md);
}

.base-section-head__action {
  flex: none;
}

@container (min-width: 48rem) {
  .base-section-head__row {
    flex-direction: row;
    align-items: flex-end;
    justify-content: space-between;
  }
}
</style>
