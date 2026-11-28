<script setup lang="ts">
/**
 * Image and text side by side (stacked on small screens).
 * Slots: `media` (e.g. a BaseImage, optionally with a BaseBlob behind it) and default (text).
 * Mobile first: stacked by default, two columns once its own width reaches 48rem
 * (container query, so it also stacks in a narrow column on a wide screen).
 */
withDefaults(
  defineProps<{
    /** Put the image on the right instead of the left (from two columns on) */
    reverse?: boolean
  }>(),
  { reverse: false },
)
</script>

<template>
  <div class="base-media-text">
    <div class="base-media-text__grid" :class="{ 'base-media-text__grid--reverse': reverse }">
      <div class="base-media-text__media">
        <slot name="media" />
      </div>
      <div class="base-media-text__text">
        <slot />
      </div>
    </div>
  </div>
</template>

<style scoped>
/* The outer element is the container; a container cannot query its own size */
.base-media-text {
  container-type: inline-size;
}

.base-media-text__grid {
  display: grid;
  grid-template-columns: 1fr;
  align-items: center;
  gap: var(--space-lg);
}

.base-media-text__media {
  position: relative;
}

.base-media-text__text {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-md);
}

@container (min-width: 48rem) {
  .base-media-text__grid {
    grid-template-columns: 1fr 1fr;
    gap: var(--space-xl);
  }

  .base-media-text__grid--reverse .base-media-text__media {
    order: 2;
  }
}
</style>
