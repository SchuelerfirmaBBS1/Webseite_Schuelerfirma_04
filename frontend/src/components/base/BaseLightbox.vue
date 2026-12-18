<script setup lang="ts">
import { computed, onMounted, ref, useId, watch } from 'vue'
import { ChevronLeft, ChevronRight, X } from '@lucide/vue'
import BaseIcon from './BaseIcon.vue'

export interface LightboxImage {
  src: string
  /** Describe what is shown */
  alt: string
}

/**
 * Photos in big on a dark full-screen layer: one whole photo at a time (never cropped), round
 * chevron buttons on the left and right edge, × top right, caption and "Bild x von y" below.
 * Built on the native <dialog> like BaseModal: focus stays inside, Esc closes, the page behind is
 * inert. Arrow keys and a horizontal swipe browse; it wraps around at the ends. A click on the dark
 * area beside the photo closes it. Open and close it with v-model:open; `start` picks the first photo.
 * Slot `info` adds text below the photo and the counter (e.g. date, place and the full text of an
 * event), white on the dark layer in a readable column; the layer scrolls when it is long.
 * Without images and with `info`, only the text shows, centred.
 */
const props = withDefaults(
  defineProps<{
    images: LightboxImage[]
    /** Shown under the photo and read as the dialog name, e.g. the product name */
    title: string
    /** Index of the photo shown first when it opens */
    start?: number
  }>(),
  { start: 0 },
)

const open = defineModel<boolean>('open', { default: false })

const dialog = ref<HTMLDialogElement | null>(null)
const titleId = useId()
const current = ref(0)

const count = computed(() => props.images.length)
const image = computed(() => props.images[current.value] ?? null)

function sync(isOpen: boolean) {
  const el = dialog.value
  if (!el) return
  if (isOpen && !el.open) {
    current.value = Math.min(Math.max(props.start, 0), Math.max(count.value - 1, 0))
    el.showModal()
  }
  if (!isOpen && el.open) el.close()
}

watch(open, sync)
onMounted(() => sync(open.value))

function go(step: -1 | 1) {
  if (count.value > 1) current.value = (current.value + step + count.value) % count.value
}

/** Native close (Esc key or dialog.close()) */
function onClose() {
  open.value = false
}

/** The dark area around the photo (the dialog or the stage itself) closes it */
function onClick(event: MouseEvent) {
  const target = event.target as Element
  if (target === dialog.value || target.classList.contains('base-lightbox__stage')) open.value = false
}

function onKeydown(event: KeyboardEvent) {
  if (event.key === 'ArrowLeft') go(-1)
  if (event.key === 'ArrowRight') go(1)
}

/** Horizontal swipe on touch screens: at least 40px and more sideways than up or down */
let touchStart: { x: number; y: number } | null = null

function onTouchStart(event: TouchEvent) {
  const touch = event.touches[0]
  touchStart = touch ? { x: touch.clientX, y: touch.clientY } : null
}

function onTouchEnd(event: TouchEvent) {
  const touch = event.changedTouches[0]
  if (!touchStart || !touch) return
  const dx = touch.clientX - touchStart.x
  const dy = touch.clientY - touchStart.y
  touchStart = null
  if (Math.abs(dx) >= 40 && Math.abs(dx) > Math.abs(dy)) go(dx < 0 ? 1 : -1)
}
</script>

<template>
  <dialog
    ref="dialog"
    class="base-lightbox"
    :class="{ 'base-lightbox--info': $slots.info, 'base-lightbox--info-only': $slots.info && count === 0 }"
    :aria-labelledby="titleId"
    @close="onClose"
    @click="onClick"
    @keydown="onKeydown"
    @touchstart.passive="onTouchStart"
    @touchend="onTouchEnd"
  >
    <button type="button" class="base-lightbox__button base-lightbox__close" @click="open = false">
      <BaseIcon :icon="X" label="Schließen" />
    </button>

    <div v-if="count > 0" class="base-lightbox__media">
      <div class="base-lightbox__stage">
        <button v-if="count > 1" type="button" class="base-lightbox__button base-lightbox__prev" @click="go(-1)">
          <BaseIcon :icon="ChevronLeft" label="Vorheriges Bild" />
        </button>

        <img v-if="image" :key="image.src" :src="image.src" :alt="image.alt" class="base-lightbox__image" />

        <button v-if="count > 1" type="button" class="base-lightbox__button base-lightbox__next" @click="go(1)">
          <BaseIcon :icon="ChevronRight" label="Nächstes Bild" />
        </button>
      </div>

      <p class="base-lightbox__caption">
        <!-- With info the title is in the info; here it only names the dialog -->
        <strong :id="titleId" :class="{ 'sr-only': $slots.info }">{{ title }}</strong>
        <span v-if="count > 1" aria-live="polite">Bild {{ current + 1 }} von {{ count }}</span>
      </p>
    </div>

    <!-- Without images the title still names the dialog -->
    <strong v-else :id="titleId" class="sr-only">{{ title }}</strong>

    <!-- $slots in the template, not in a computed: slots are not reactive there -->
    <section v-if="$slots.info" class="base-lightbox__info">
      <slot name="info" />
    </section>
  </dialog>
</template>

<style scoped>
/* The whole screen; the native backdrop is not used, the dialog itself is the dark layer */
.base-lightbox {
  width: 100vw;
  max-width: none;
  height: 100dvh;
  max-height: none;
  margin: 0;
  /* Room above the photo for the × button, so it never covers the photo */
  padding: calc(var(--tap-min) + var(--space-md) * 2) var(--space-md) var(--space-md);
  border: 0;
  /* Semi-transparent: the page stays faintly visible behind, like a lightbox should */
  background: color-mix(in srgb, var(--color-ink) 94%, transparent);
  color: var(--color-white);
}

.base-lightbox[open] {
  display: grid;
  grid-template-rows: minmax(0, 1fr);
  gap: var(--space-md);
}

/* Photo and caption below it */
.base-lightbox__media {
  display: grid;
  grid-template-rows: minmax(0, 1fr) auto;
  gap: var(--space-sm);
  min-height: 0;
}

.base-lightbox::backdrop {
  background: transparent;
}

/* Photo between the two arrows; on phones the arrows sit on the photo's edges */
.base-lightbox__stage {
  position: relative;
  display: flex;
  align-items: center;
  justify-content: center;
  min-height: 0;
}

.base-lightbox__image {
  display: block;
  max-width: 100%;
  max-height: 100%;
  border-radius: var(--radius-sm);
  object-fit: contain;
}

/* Exactly the BaseSlider arrows (user 2026-12-16: same as on the product cards), also on the dark
   layer: white, blue border, small blue offset shadow, cream on hover */
.base-lightbox__button {
  display: grid;
  width: var(--tap-min);
  height: var(--tap-min);
  place-items: center;
  padding: 0;
  border: var(--border);
  border-radius: 50%;
  background: var(--color-white);
  box-shadow: var(--shadow-offset-pressed) var(--color-blue);
  color: var(--color-ink);
  cursor: pointer;
  transition: background-color var(--duration-fast) var(--ease-out);
}

@media (hover: hover) {
  .base-lightbox__button:hover {
    background: var(--color-cream);
  }
}

.base-lightbox__prev,
.base-lightbox__next {
  position: absolute;
  z-index: 1;
  top: 50%;
  translate: 0 -50%;
}

.base-lightbox__prev {
  left: 0;
}

.base-lightbox__next {
  right: 0;
}

.base-lightbox__close {
  position: absolute;
  z-index: 2;
  top: var(--space-md);
  right: var(--space-md);
}

/* From tablet on the arrows get their own room beside the photo */
@media (min-width: 48rem) {
  .base-lightbox {
    padding-inline: var(--space-lg);
    padding-bottom: var(--space-lg);
  }

  .base-lightbox__stage {
    padding: 0 calc(var(--tap-min) + var(--space-md));
  }
}

/* Info below the photo: white text on the dark layer, in a readable column */
.base-lightbox__info {
  --color-fg: var(--color-white);
  --color-bg: var(--color-ink);
  --color-line: var(--color-white);
  --color-highlight: var(--color-terracotta);
  --shadow-color: var(--color-terracotta);

  width: 100%;
  max-width: 40rem;
  margin-inline: auto;
  color: var(--color-white);
}

/* With info the layer scrolls: the photo keeps a fixed share of the screen, the text follows */
/* With info: plain block flow (photo, counter, text one below the other) that scrolls. A grid row
   here came out shorter than a big photo, so the text slid over the counter */
.base-lightbox--info[open] {
  display: block;
  overflow-y: auto;
}

.base-lightbox--info .base-lightbox__media {
  margin-bottom: var(--space-md);
}

/* The counter line keeps its height also with one photo, so the overlap below stays the same */
.base-lightbox--info .base-lightbox__caption {
  min-height: 1.5em;
}

/* The info moves up so its first element (the date sticker of an event) sits on the photo's
   bottom edge, like on the polaroid card (user 2026-12-17: looks good, leaves more room for the
   text). The counter stays centred beside it. Pulled up by: margin below the photo area, the
   counter line, the gap above it, and half a sticker */
.base-lightbox--info:not(.base-lightbox--info-only) .base-lightbox__info {
  position: relative;
  z-index: 1;
  margin-top: calc(-1 * (var(--space-md) + 1.5em + var(--space-sm) + 2.5rem));
}

/* The photo area is as tall as the photo (at most 60% of the screen), so the counter and the text
   follow right below it instead of under an empty box. A flex column, not the grid of the plain
   lightbox: there the 1fr row got shorter than a big photo and the counter slid under it */
.base-lightbox--info .base-lightbox__media {
  display: flex;
  flex-direction: column;
}

/* Never shorter than the photo (the plain lightbox lets the stage shrink with min-height: 0) */
.base-lightbox--info .base-lightbox__stage {
  flex-shrink: 0;
}

.base-lightbox--info .base-lightbox__image {
  max-height: min(60dvh, 44rem);
}

/* Info without images: only the text, centred on the screen */
.base-lightbox--info-only[open] {
  display: grid;
  grid-template-rows: auto;
  align-content: center;
}

.base-lightbox__caption {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: var(--space-xs) var(--space-md);
  font-size: var(--text-sm);
  text-align: center;
}
</style>
