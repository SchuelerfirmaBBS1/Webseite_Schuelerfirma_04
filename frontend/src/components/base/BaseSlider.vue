<script setup lang="ts">
import { ref } from 'vue'
import { ArrowLeft, ArrowRight } from '@lucide/vue'
import BaseIcon from './BaseIcon.vue'
import BaseImage from './BaseImage.vue'

export interface SliderImage {
  src: string
  /** Describe what is shown */
  alt: string
}

/**
 * Image slider for media-text blocks: one image at a time in the usual BaseImage frame,
 * round arrow buttons on the left and right edge. The track is a native horizontal
 * scroller with snap points, so touch swipe and trackpads work without extra code; the
 * arrows scroll one image and wrap around at the ends. Screen readers hear "Bild x von y".
 * Use frame organic/plain (offset and blob shadows would be clipped by the scroller).
 */
const props = withDefaults(
  defineProps<{
    images: SliderImage[]
    /** Names the slider for screen readers, e.g. "Schlüsselanhänger" */
    label: string
    /** Same values as BaseImage ratio, e.g. '1 / 1', '4 / 3' */
    ratio?: string
    frame?: 'organic' | 'plain'
  }>(),
  { ratio: '4 / 3', frame: 'organic' },
)

const track = ref<HTMLElement | null>(null)
const current = ref(0)

/** Keep the counter in sync when the user swipes or scrolls instead of using the arrows */
function onScroll() {
  const el = track.value
  if (!el || el.clientWidth === 0) return
  current.value = Math.round(el.scrollLeft / el.clientWidth)
}

function go(step: number) {
  const el = track.value
  const count = props.images.length
  if (!el || count === 0) return
  const next = (current.value + step + count) % count
  current.value = next
  // scrollTo's own animation ignores the CSS reduced-motion rule, so check it here
  const reduceMotion = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
  el.scrollTo({ left: next * el.clientWidth, behavior: reduceMotion ? 'auto' : 'smooth' })
}
</script>

<template>
  <div
    class="base-slider"
    :class="{ 'base-slider--organic': frame === 'organic' }"
    role="region"
    aria-roledescription="Karussell"
    :aria-label="label"
  >
    <ul ref="track" class="base-slider__track" @scroll.passive="onScroll">
      <li
        v-for="(image, index) in images"
        :key="index"
        class="base-slider__slide"
        aria-roledescription="Bild"
        :aria-label="`${index + 1} von ${images.length}`"
      >
        <BaseImage :src="image.src" :alt="image.alt" :ratio="ratio" frame="plain" />
      </li>
    </ul>

    <template v-if="images.length > 1">
      <button
        type="button"
        class="base-slider__arrow base-slider__arrow--prev"
        aria-label="Vorheriges Bild"
        @click="go(-1)"
      >
        <BaseIcon :icon="ArrowLeft" />
      </button>
      <button
        type="button"
        class="base-slider__arrow base-slider__arrow--next"
        aria-label="Nächstes Bild"
        @click="go(1)"
      >
        <BaseIcon :icon="ArrowRight" />
      </button>
      <p class="sr-only" aria-live="polite">Bild {{ current + 1 }} von {{ images.length }}</p>
    </template>
  </div>
</template>

<style scoped>
.base-slider {
  position: relative;
  border-radius: var(--radius-md);
}

.base-slider--organic {
  border-radius: var(--radius-organic);
}

/* The track carries the frame's corners, so every slide is clipped to the same shape */
.base-slider__track {
  display: grid;
  grid-auto-columns: 100%;
  grid-auto-flow: column;
  margin: 0;
  padding: 0;
  overflow-x: auto;
  border-radius: inherit;
  list-style: none;
  overscroll-behavior-x: contain;
  scroll-snap-type: x mandatory;
  scrollbar-width: none;
}

.base-slider__track::-webkit-scrollbar {
  display: none;
}

.base-slider__slide {
  scroll-snap-align: start;
}

/* The track already rounds the outer corners; slides stay square so no gap shows mid-swipe */
.base-slider__slide :deep(.base-image) {
  border-radius: 0;
}

/* Round arrows centred on the left and right edge, inside the image */
.base-slider__arrow {
  position: absolute;
  top: 50%;
  display: grid;
  place-items: center;
  width: var(--tap-min);
  height: var(--tap-min);
  border: var(--border);
  border-radius: 50%;
  background: var(--color-white);
  box-shadow: var(--shadow-offset-pressed) var(--shadow-color);
  color: var(--color-ink);
  cursor: pointer;
  transform: translateY(-50%);
  transition: background-color var(--duration-fast) var(--ease-out);
}

.base-slider__arrow--prev {
  left: var(--space-sm);
}

.base-slider__arrow--next {
  right: var(--space-sm);
}

@media (hover: hover) {
  .base-slider__arrow:hover {
    background: var(--color-cream);
  }
}
</style>
