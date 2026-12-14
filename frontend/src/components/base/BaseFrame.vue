<script setup lang="ts">
import BaseSticker from './BaseSticker.vue'

/**
 * Playful round photo frame for heroes: the round photo sits in a white passe-partout, a
 * coloured blob plate is rotated the other way behind it, and the whole frame is tilted.
 * (The former arch shape was removed on 2026-11-29: it looked stiff next to the blobs.)
 * Rules: only for the hero or image collages; never in cards, galleries or BaseMediaText
 * (use BaseImage there; in media-text with frame="blob" or frame="organic");
 * at most one plate colour per frame, from the core palette.
 * Without `src` it shows a plain white circle as a placeholder until a photo exists.
 */
withDefaults(
  defineProps<{
    /** Photo URL; leave out for a white placeholder circle */
    src?: string
    /** Describe what is shown; empty only for purely decorative photos */
    alt: string
    /** Colour of the plate behind the photo */
    plate?: 'blue' | 'terracotta' | 'ink' | 'sage'
    /** Direction of the tilt; alternate when two frames are near each other */
    tilt?: 'left' | 'right'
    /** Short sticker on the lower left corner, e.g. "Print" (a BaseSticker, same three tones) */
    label?: string
    labelTone?: 'terracotta' | 'blue' | 'cream'
    /** corner: on the lower left corner (default); raised: higher up and further out,
     *  for a large single frame where the corner sticker would look lost */
    labelPosition?: 'corner' | 'raised'
  }>(),
  { plate: 'blue', tilt: 'left', labelTone: 'cream', labelPosition: 'corner' },
)
</script>

<template>
  <figure
    class="base-frame"
    :class="{
      'base-frame--plate-blue': plate === 'blue',
      'base-frame--plate-terracotta': plate === 'terracotta',
      'base-frame--plate-ink': plate === 'ink',
      'base-frame--plate-sage': plate === 'sage',
      'base-frame--tilt-right': tilt === 'right',
    }"
  >
    <span class="base-frame__plate" aria-hidden="true"></span>
    <img v-if="src" :src="src" :alt="alt" class="base-frame__img" loading="lazy" />
    <!-- Same box as the photo (white background, passe-partout, round), just empty -->
    <span
      v-else
      class="base-frame__img"
      role="img"
      :aria-label="alt || 'Bildplatzhalter'"
    ></span>
    <figcaption
      v-if="label"
      class="base-frame__label"
      :class="{ 'base-frame__label--raised': labelPosition === 'raised' }"
    >
      <BaseSticker :tone="labelTone">{{ label }}</BaseSticker>
    </figcaption>
  </figure>
</template>

<style scoped>
.base-frame {
  --frame-tilt: -6deg;

  position: relative;
  isolation: isolate;
  width: 100%;
  margin: 0;
  transform: rotate(var(--frame-tilt));
}

.base-frame--tilt-right {
  --frame-tilt: 6deg;
}

/* The plate is a little larger than the photo and turned against the tilt */
.base-frame__plate {
  position: absolute;
  z-index: -1;
  inset: calc(var(--space-xs) * -1.5);
  background: var(--plate-color);
  transform: rotate(calc(var(--frame-tilt) * -0.8));
}

.base-frame__img {
  display: block;
  width: 100%;
  height: 100%;
  border: var(--border-frame);
  background: var(--color-white);
  object-fit: cover;
  transition: transform var(--duration-normal) var(--ease-out);
}

@media (hover: hover) {
  .base-frame:hover .base-frame__img {
    transform: rotate(calc(var(--frame-tilt) * -0.5)) scale(1.03);
  }
}

/* Round photo on a blob plate */
.base-frame {
  aspect-ratio: 1 / 1;
}

.base-frame__img {
  border-radius: 50%;
}

.base-frame__plate {
  border-radius: var(--radius-blob);
}

/* Plate colours (core palette only) */
.base-frame--plate-blue {
  --plate-color: var(--color-blue);
}

.base-frame--plate-terracotta {
  --plate-color: var(--color-terracotta);
}

.base-frame--plate-ink {
  --plate-color: var(--color-ink);
}

.base-frame--plate-sage {
  --plate-color: var(--color-sage);
}

/* Label: a BaseSticker overlapping the lower left corner; the caption undoes the frame
   tilt, so the sticker keeps its own small tilt */
.base-frame__label {
  position: absolute;
  bottom: var(--space-sm);
  left: calc(var(--space-sm) * -1);
  transform: rotate(calc(var(--frame-tilt) * -1));
}

/* Sticks out at most the page gutter minus a small gap, so it never leaves the screen when
   the frame fills a phone-wide column */
.base-frame__label--raised {
  bottom: var(--space-xl);
  left: calc(min(var(--space-lg), var(--container-padding) - var(--space-xs)) * -1);
}
</style>
