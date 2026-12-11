<script setup lang="ts">
import { computed, useId } from 'vue'
import { blobPaths, blobUnitTransform, type BlobShape } from './blobPaths'

/**
 * Image with the site's frame styles. Without `src` it shows a neutral placeholder,
 * useful while real photos are missing.
 */
const props = withDefaults(
  defineProps<{
    src?: string
    /** Required for real images; describe what is shown */
    alt?: string
    /** e.g. '4 / 3', '1 / 1', '16 / 9' */
    ratio?: string
    /** offset: hard shadow (blue, terracotta on dark sections); organic: asymmetric corners;
     *  blob: clipped to the BaseBlob outline with the hard shadow in the same shape
     *  (use ratio 1 / 1; never put it on top of a BaseBlob); plain: none */
    frame?: 'offset' | 'organic' | 'blob' | 'plain'
    /** Outline for frame="blob"; alternate when two blob photos are near each other */
    blobShape?: BlobShape
    /** cover fills the ratio and crops; contain shows the whole photo on cream (e.g. enlarged views) */
    fit?: 'cover' | 'contain'
  }>(),
  { alt: '', ratio: '4 / 3', frame: 'offset', blobShape: 1, fit: 'cover' },
)

// Every instance needs its own clipPath id, or two blob photos would share one outline
const clipId = `base-image-blob-${useId()}`
const clipStyle = computed(() =>
  props.frame === 'blob' ? { clipPath: `url(#${clipId})` } : undefined,
)
</script>

<template>
  <figure
    class="base-image"
    :class="{
      'base-image--offset': frame === 'offset',
      'base-image--organic': frame === 'organic',
      'base-image--blob': frame === 'blob',
      'base-image--plain': frame === 'plain',
      'base-image--contain': fit === 'contain',
    }"
    :style="{ aspectRatio: ratio }"
  >
    <svg v-if="frame === 'blob'" class="base-image__clip" aria-hidden="true" focusable="false">
      <clipPath :id="clipId" clipPathUnits="objectBoundingBox">
        <path :d="blobPaths[blobShape]" :transform="blobUnitTransform" />
      </clipPath>
    </svg>
    <img v-if="src" :src="src" :alt="alt" class="base-image__img" :style="clipStyle" loading="lazy" />
    <div
      v-else
      class="base-image__placeholder"
      :style="clipStyle"
      role="img"
      :aria-label="alt || 'Bildplatzhalter'"
    >
      <span aria-hidden="true">Bild</span>
    </div>
    <figcaption v-if="$slots.caption" class="base-image__caption"><slot name="caption" /></figcaption>
  </figure>
</template>

<style scoped>
.base-image {
  position: relative;
  margin: 0;
  border-radius: var(--radius-md);
}

.base-image__img,
.base-image__placeholder {
  width: 100%;
  height: 100%;
  border-radius: inherit;
  object-fit: cover;
}

.base-image__placeholder {
  display: grid;
  place-items: center;
  border: 2px dashed var(--color-grey);
  background: var(--color-cream);
  color: var(--color-placeholder);
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
  text-transform: uppercase;
}

.base-image--contain {
  background: var(--color-cream);
}

.base-image--contain .base-image__img {
  object-fit: contain;
}

.base-image--offset {
  box-shadow: var(--shadow-offset) var(--shadow-color);
}

.base-image--organic {
  border-radius: var(--radius-organic);
}

/* drop-shadow follows the clipped outline, so the offset shadow has the blob's shape too */
.base-image--blob {
  border-radius: 0;
  filter: drop-shadow(var(--shadow-offset) var(--shadow-color));
}

/* Holds only the clipPath definition; it must stay rendered (not display: none) to be usable */
.base-image__clip {
  position: absolute;
  width: 0;
  height: 0;
  overflow: hidden;
}

.base-image--plain {
  border-radius: var(--radius-sm);
}

.base-image__caption {
  position: absolute;
  bottom: var(--space-xs);
  left: var(--space-xs);
  padding: 0 var(--space-xs);
  border-radius: var(--radius-pill);
  background: var(--color-white);
  color: var(--color-ink);
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  line-height: 1.8;
}
</style>
