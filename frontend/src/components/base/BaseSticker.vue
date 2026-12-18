<script setup lang="ts">
/**
 * Slightly rotated label, like a sticker on a box. For short playful notes
 * ("Mit Ideen gemacht!"), at most one per section.
 */
withDefaults(
  defineProps<{
    tone?: 'terracotta' | 'blue' | 'cream'
    /** Rotation direction */
    tilt?: 'left' | 'right'
  }>(),
  { tone: 'terracotta', tilt: 'left' },
)
</script>

<template>
  <span
    class="base-sticker"
    :class="{
      'base-sticker--terracotta': tone === 'terracotta',
      'base-sticker--blue': tone === 'blue',
      'base-sticker--cream': tone === 'cream',
      'base-sticker--left': tilt === 'left',
      'base-sticker--right': tilt === 'right',
    }"
  >
    <slot />
  </span>
</template>

<style scoped>
/* Shadow and face are two layers behind the text instead of box-shadow + background.
   A box-shadow is never painted under its own box, so on the rotated sticker the page
   showed through the smoothed edge pixels as a thin light line around the border. */
.base-sticker {
  position: relative;
  isolation: isolate;
  display: inline-block;
  padding: var(--space-xs) var(--space-sm);
  border: var(--border-width) solid transparent; /* keeps the size; the face draws the line */
  border-radius: var(--radius-sm);
  font-family: var(--font-display), serif;
  font-size: var(--text-md);
  font-weight: var(--weight-bold);
  line-height: 1.2;
  white-space: nowrap;
  transition: transform var(--duration-normal) var(--ease-out);
}

.base-sticker::before,
.base-sticker::after {
  content: '';
  position: absolute;
  inset: calc(var(--border-width) * -1);
  border-radius: inherit;
}

/* Shadow layer: a full copy of the shape, moved down right, so it also sits under the edge */
.base-sticker::before {
  z-index: -2;
  background: var(--sticker-shadow, var(--shadow-color));
  transform: translate(var(--shadow-distance), var(--shadow-distance));
}

/* Face layer: fill colour and border */
.base-sticker::after {
  z-index: -1;
  border: var(--border);
  background: var(--sticker-bg);
}

.base-sticker--left {
  transform: rotate(-4deg);
}

.base-sticker--right {
  transform: rotate(3deg);
}

@media (hover: hover) {
  .base-sticker:hover {
    transform: rotate(0deg) scale(1.03);
  }
}

/* Always a blue shadow, also on dark sections (where --shadow-color is terracotta): the sticker
   never has face and shadow in the same colour (like the accent button) */
.base-sticker--terracotta {
  --sticker-shadow: var(--color-blue);
  --sticker-bg: var(--color-terracotta);

  color: var(--color-ink);
}

/* Blue surface, so the shadow switches to terracotta */
.base-sticker--blue {
  --sticker-shadow: var(--color-terracotta);
  --sticker-bg: var(--color-blue);

  color: var(--color-white);
}

.base-sticker--cream {
  --sticker-bg: var(--color-cream);

  color: var(--color-ink);
}
</style>
