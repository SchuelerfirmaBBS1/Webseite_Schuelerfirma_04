<script setup lang="ts">
/**
 * Large, quiet background shape behind a whole section (Micky's front page): far bigger than
 * BaseBlob, sits at a section edge and is usually cut off by it. Never behind a single image
 * (that is BaseBlob or BaseImage frame="blob") and never on text.
 * - solid: filled organic shape, e.g. white behind the cream front page hero
 * - outline: organic line as strong as the swirls (--decor-line), faint (12 %), for dark sections
 * - circle: faint round area (10 %, crisp edge), for dark sections
 * Size and position come from the parent (absolute, width and height); it never takes clicks.
 */
withDefaults(
  defineProps<{
    variant?: 'solid' | 'outline' | 'circle'
    /** solid: white on cream, cream on white. outline/circle: cream or blue on dark sections */
    color?: 'white' | 'cream' | 'blue' | 'terracotta'
  }>(),
  { variant: 'solid', color: 'white' },
)
</script>

<template>
  <span
    class="base-shape"
    :class="{
      'base-shape--outline': variant === 'outline',
      'base-shape--circle': variant === 'circle',
      'base-shape--cream': color === 'cream',
      'base-shape--blue': color === 'blue',
      'base-shape--terracotta': color === 'terracotta',
    }"
    aria-hidden="true"
  ></span>
</template>

<style scoped>
/* Default: solid white organic shape */
.base-shape {
  --shape-color: var(--color-white);

  display: block;
  border-radius: 53% 47% 38% 62% / 48% 40% 60% 52%;
  background: var(--shape-color);
  pointer-events: none;
}

.base-shape--cream {
  --shape-color: var(--color-cream);
}

.base-shape--blue {
  --shape-color: var(--color-blue);
}

.base-shape--terracotta {
  --shape-color: var(--color-terracotta);
}

/* A line only, as strong as the swirls (--decor-line), faint so it never competes with the content */
.base-shape--outline {
  border: var(--decor-line) solid color-mix(in srgb, var(--shape-color) 12%, transparent);
  border-radius: 42% 58% 63% 37% / 44% 39% 61% 56%;
  background: none;
}

/* A faint round area, crisp edge (no blur: user 2026-12-16) */
.base-shape--circle {
  border-radius: 50%;
  background: color-mix(in srgb, var(--shape-color) 10%, transparent);
}
</style>
