<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { ChevronLeft, ChevronRight } from '@lucide/vue'
import BaseIcon from './BaseIcon.vue'
import BaseImage from './BaseImage.vue'

export interface SliderImage {
  /** Without src the slide shows BaseImage's neutral placeholder */
  src?: string
  /** Describe what is shown */
  alt: string
}

/**
 * Image slider for media-text blocks: one image at a time in the usual BaseImage frame,
 * round buttons with chevrons (< >) on the left and right edge. The track is a native horizontal
 * scroller with snap points, so touch swipe and trackpads work without extra code.
 * Not endless on purpose: at the first and last image the arrow in that direction is greyed out
 * (a loop would need copies of the end slides and a hidden jump; with few images it adds little).
 * Screen readers hear "Bild x von y".
 * Use frame organic/plain (offset and blob shadows would be clipped by the scroller).
 * Emits `change` with the index of the image in view, so text beside the slider can follow it.
 * With `zoomable` every image is a button that emits `open` with its index (e.g. for a lightbox
 * in a BaseModal); `start` picks the image shown first, `fit="contain"` shows whole photos.
 */
const props = withDefaults(
  defineProps<{
    images: SliderImage[]
    /** Names the slider for screen readers, e.g. "Schlüsselanhänger" */
    label: string
    /** Same values as BaseImage ratio, e.g. '1 / 1', '4 / 3' */
    ratio?: string
    frame?: 'organic' | 'plain'
    /** Same as BaseImage fit: cover crops to the ratio, contain shows the whole photo on cream */
    fit?: 'cover' | 'contain'
    /** Index of the image shown first */
    start?: number
    /** Images are buttons that emit `open` (enlarge) */
    zoomable?: boolean
    /** inside: on the image edges (compact, e.g. cards); outside: in their own columns beside the
     *  image, so they cover nothing (where there is room, e.g. a modal) */
    arrows?: 'inside' | 'outside'
  }>(),
  { ratio: '4 / 3', frame: 'organic', fit: 'cover', start: 0, zoomable: false, arrows: 'inside' },
)

const emit = defineEmits<{
  /** Index of the image now in view (0 .. images.length - 1) */
  change: [index: number]
  /** A zoomable image was clicked */
  open: [index: number]
}>()

const track = ref<HTMLElement | null>(null)
/** Index of the image shown (0 .. count - 1) */
const current = ref(Math.min(Math.max(props.start, 0), Math.max(props.images.length - 1, 0)))
watch(current, (index) => emit('change', index))

const count = computed(() => props.images.length)
const atStart = computed(() => current.value === 0)
const atEnd = computed(() => current.value >= count.value - 1)

function reducedMotion() {
  return window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false
}

function scrollToIndex(index: number, smooth: boolean) {
  const el = track.value
  if (!el) return
  el.scrollTo({ left: index * el.clientWidth, behavior: smooth && !reducedMotion() ? 'smooth' : 'auto' })
}

function indexNow() {
  const el = track.value
  if (!el || el.clientWidth === 0) return null
  return Math.min(count.value - 1, Math.max(0, Math.round(el.scrollLeft / el.clientWidth)))
}

/** True while an arrow click animates the track: `current` already names the target, and the
 *  positions passed on the way (still near the old image at first) must not set it back */
let animating = false
let settleTimer: ReturnType<typeof setTimeout> | undefined

/** Keep the counter in sync while the user swipes */
function onScroll() {
  const index = indexNow()
  if (index !== null && !animating) current.value = index
  // Ends the arrow animation once scrolling stops (also where scrollend is missing, e.g. Safari)
  clearTimeout(settleTimer)
  settleTimer = setTimeout(onSettled, 120)
}

function onSettled() {
  clearTimeout(settleTimer)
  animating = false
  const index = indexNow()
  if (index !== null) current.value = index
}

function go(step: number) {
  const target = current.value + step
  if (target < 0 || target >= count.value) return
  animating = true
  current.value = target
  scrollToIndex(target, true)
}

let resizeObserver: ResizeObserver | null = null

onMounted(() => {
  if (current.value > 0) scrollToIndex(current.value, false)
  track.value?.addEventListener('scrollend', onSettled)
  // Keep the same image in view when the width changes (the scroll offset depends on it)
  if (typeof ResizeObserver !== 'undefined' && track.value) {
    resizeObserver = new ResizeObserver(() => scrollToIndex(current.value, false))
    resizeObserver.observe(track.value)
  }
})

onBeforeUnmount(() => {
  clearTimeout(settleTimer)
  track.value?.removeEventListener('scrollend', onSettled)
  resizeObserver?.disconnect()
})
</script>

<template>
  <div
    class="base-slider"
    :class="{
      'base-slider--organic': frame === 'organic',
      'base-slider--arrows-outside': arrows === 'outside' && count > 1,
    }"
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
        :aria-label="`${index + 1} von ${count}`"
      >
        <button
          v-if="zoomable"
          type="button"
          class="base-slider__zoom"
          :aria-label="`Bild vergrößern: ${image.alt}`"
          @click="emit('open', index)"
        >
          <BaseImage :src="image.src" alt="" :ratio="ratio" :fit="fit" frame="plain" />
        </button>
        <BaseImage v-else :src="image.src" :alt="image.alt" :ratio="ratio" :fit="fit" frame="plain" />
      </li>
    </ul>

    <template v-if="count > 1">
      <button
        type="button"
        class="base-slider__arrow base-slider__arrow--prev"
        aria-label="Vorheriges Bild"
        :aria-disabled="atStart"
        @click="go(-1)"
      >
        <BaseIcon :icon="ChevronLeft" />
      </button>
      <button
        type="button"
        class="base-slider__arrow base-slider__arrow--next"
        aria-label="Nächstes Bild"
        :aria-disabled="atEnd"
        @click="go(1)"
      >
        <BaseIcon :icon="ChevronRight" />
      </button>
      <p class="sr-only" aria-live="polite">Bild {{ current + 1 }} von {{ count }}</p>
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

/* The whole image is the button; the focus ring sits inside, the track clips everything outside */
.base-slider__zoom {
  position: relative;
  display: block;
  width: 100%;
  padding: 0;
  border: 0;
  background: none;
  cursor: zoom-in;
}

/* The ring is drawn on a layer above the image (a shadow on the button itself would sit under
   it): --focus-ring turned inward, written out because the token lists two shadows */
.base-slider__zoom:focus-visible {
  outline-offset: -5px;
  box-shadow: none;
}

.base-slider__zoom:focus-visible::after {
  position: absolute;
  inset: 0;
  box-shadow:
    inset 0 0 0 3px var(--color-white),
    inset 0 0 0 5px var(--color-blue);
  content: '';
  pointer-events: none;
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

/* aria-disabled instead of disabled: a disabled button would drop keyboard focus at the last
   image. go() ignores the click. Same disabled look as BaseCheckbox */
.base-slider__arrow[aria-disabled='true'] {
  opacity: 0.5;
  cursor: not-allowed;
}

/* Arrows outside: three columns, the image in the middle keeps the frame's corners */
.base-slider--arrows-outside {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: var(--space-sm);
  border-radius: 0;
}

.base-slider--arrows-outside .base-slider__track {
  grid-area: 1 / 2;
  border-radius: var(--radius-md);
}

.base-slider--organic.base-slider--arrows-outside .base-slider__track {
  border-radius: var(--radius-organic);
}

.base-slider--arrows-outside .base-slider__arrow {
  position: static;
  transform: none;
}

.base-slider--arrows-outside .base-slider__arrow--prev {
  grid-area: 1 / 1;
}

.base-slider--arrows-outside .base-slider__arrow--next {
  grid-area: 1 / 3;
}

@media (hover: hover) {
  .base-slider__arrow:not([aria-disabled='true']):hover {
    background: var(--color-cream);
  }
}
</style>
