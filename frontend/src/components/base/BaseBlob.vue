<script setup lang="ts">
import { blobPaths as paths } from './blobPaths'

/**
 * Decorative organic shape, placed behind images or text.
 * Position it from the parent (e.g. absolute with inset values); it never takes clicks.
 * cream is meant for white sections, white for cream sections.
 * For a photo in blob form use BaseImage frame="blob" instead of a photo on top of this shape.
 */
withDefaults(
  defineProps<{
    color?: 'cream' | 'white' | 'sage' | 'terracotta' | 'blue'
    /** Second, offset shape behind it in the shadow colour (blue, terracotta on dark sections) */
    offset?: boolean
    /** One of two outlines, so neighbouring blobs don't look identical */
    shape?: 1 | 2
  }>(),
  { color: 'cream', offset: false, shape: 1 },
)

</script>

<template>
  <svg
    class="base-blob"
    :class="{
      'base-blob--cream': color === 'cream',
      'base-blob--white': color === 'white',
      'base-blob--sage': color === 'sage',
      'base-blob--terracotta': color === 'terracotta',
      'base-blob--blue': color === 'blue',
    }"
    viewBox="0 0 460 460"
    aria-hidden="true"
    focusable="false"
  >
    <path v-if="offset" class="base-blob__offset" :d="paths[shape]" transform="translate(14 14)" />
    <path class="base-blob__shape" :d="paths[shape]" />
  </svg>
</template>

<style scoped>
.base-blob {
  width: 100%;
  height: auto;
  overflow: visible;
  pointer-events: none;
}

.base-blob__offset {
  fill: var(--shadow-color);
}

.base-blob--cream .base-blob__shape {
  fill: var(--color-cream);
}

.base-blob--white .base-blob__shape {
  fill: var(--color-white);
}

.base-blob--sage .base-blob__shape {
  fill: var(--color-sage);
}

.base-blob--terracotta .base-blob__shape {
  fill: var(--color-terracotta);
}

.base-blob--blue .base-blob__shape {
  fill: var(--color-blue);
}
</style>
