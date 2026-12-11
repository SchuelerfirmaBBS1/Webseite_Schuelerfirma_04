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
 * Endless: a copy of the last image sits before the first and a copy of the first after
 * the last. When scrolling comes to rest on a copy, the track jumps without animation to the
 * real image, so after the last image the first simply follows (both ways, arrows and swipe).
 * Screen readers hear "Bild x von y"; the copies are hidden from them.
 * Use frame organic/plain (offset and blob shadows would be clipped by the scroller).
 * Emits `change` with the index of the image in view, so text beside the slider can follow it.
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

const emit = defineEmits<{
  /** Index of the real image now in view (0 .. images.length - 1) */
  change: [index: number]
}>()

const track = ref<HTMLElement | null>(null)
/** Index of the real image shown (0 .. count - 1) */
const current = ref(0)
watch(current, (index) => emit('change', index))

const count = computed(() => props.images.length)
const endless = computed(() => count.value > 1)

/** Slides in the track: [copy of last, ...images, copy of first] when endless */
const slides = computed(() => {
  const real = props.images.map((image, index) => ({ image, index, copy: false }))
  if (!endless.value) return real
  const last = props.images[count.value - 1]!
  const first = props.images[0]!
  return [
    { image: last, index: count.value - 1, copy: true },
    ...real,
    { image: first, index: 0, copy: true },
  ]
})

/** Track position (in slides) of a real image index */
const position = (index: number) => (endless.value ? index + 1 : index)

function reducedMotion() {
  return window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false
}

function scrollToPosition(pos: number, smooth: boolean) {
  const el = track.value
  if (!el) return
  el.scrollTo({ left: pos * el.clientWidth, behavior: smooth && !reducedMotion() ? 'smooth' : 'auto' })
}

function positionNow() {
  const el = track.value
  if (!el || el.clientWidth === 0) return null
  return Math.round(el.scrollLeft / el.clientWidth)
}

/** Real image index for a track position (copies map to the image they copy) */
function indexAt(pos: number) {
  if (!endless.value) return pos
  return (pos - 1 + count.value) % count.value
}

/** Keep the counter in sync while the user swipes or the track animates */
function onScroll() {
  const pos = positionNow()
  if (pos !== null) current.value = indexAt(pos)
  if (!supportsScrollEnd) {
    clearTimeout(settleTimer)
    settleTimer = setTimeout(onSettled, 120)
  }
}

/** Once scrolling has come to rest on a copy, jump without animation to the real image */
function onSettled() {
  const pos = positionNow()
  if (pos === null || !endless.value) return
  if (pos === 0) scrollToPosition(count.value, false)
  else if (pos === count.value + 1) scrollToPosition(1, false)
}

function go(step: number) {
  if (count.value === 0) return
  const pos = positionNow() ?? position(current.value)
  if (endless.value) {
    // Moves onto a copy at the ends; onSettled then swaps to the real image
    scrollToPosition(Math.min(count.value + 1, Math.max(0, pos + step)), true)
  } else {
    scrollToPosition((pos + step + count.value) % count.value, true)
  }
  current.value = (current.value + step + count.value) % count.value
}

const supportsScrollEnd = typeof window !== 'undefined' && 'onscrollend' in window
let settleTimer: ReturnType<typeof setTimeout> | undefined
let resizeObserver: ResizeObserver | null = null

onMounted(() => {
  // Start on the first real image, not on the copy in front of it
  scrollToPosition(position(0), false)
  if (supportsScrollEnd) track.value?.addEventListener('scrollend', onSettled)
  // Keep the same image in view when the width changes (the scroll offset depends on it)
  if (typeof ResizeObserver !== 'undefined' && track.value) {
    resizeObserver = new ResizeObserver(() => scrollToPosition(position(current.value), false))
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
    :class="{ 'base-slider--organic': frame === 'organic' }"
    role="region"
    aria-roledescription="Karussell"
    :aria-label="label"
  >
    <ul ref="track" class="base-slider__track" @scroll.passive="onScroll">
      <template v-for="(slide, i) in slides" :key="i">
        <!-- Copies only make the loop seamless; screen readers and keyboard skip them -->
        <li v-if="slide.copy" class="base-slider__slide base-slider__slide--copy" aria-hidden="true" inert>
          <BaseImage :src="slide.image.src" alt="" :ratio="ratio" frame="plain" />
        </li>
        <li
          v-else
          class="base-slider__slide"
          aria-roledescription="Bild"
          :aria-label="`${slide.index + 1} von ${count}`"
        >
          <BaseImage :src="slide.image.src" :alt="slide.image.alt" :ratio="ratio" frame="plain" />
        </li>
      </template>
    </ul>

    <template v-if="count > 1">
      <button
        type="button"
        class="base-slider__arrow base-slider__arrow--prev"
        aria-label="Vorheriges Bild"
        @click="go(-1)"
      >
        <BaseIcon :icon="ChevronLeft" />
      </button>
      <button
        type="button"
        class="base-slider__arrow base-slider__arrow--next"
        aria-label="Nächstes Bild"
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
