<script setup lang="ts">
import { computed } from 'vue'

/**
 * Small scattered decoration from our products: swirl (pizza snail, a line), salt (a small
 * cluster of salt grains, filled) and grain (one single grain, to scatter loosely next to
 * clusters so it doesn't look tidy). Purely decorative; position it from the parent.
 * Use with care: several (also of the same kind) are fine at edges and corners, never on text;
 * two of a kind side by side only in different colours or sizes.
 * Sizes jump clearly (sm 1.5rem, md 4rem, lg 8rem); neighbours never differ by just a little.
 * Lines keep one weight (3px, round ends) at every size.
 */
const props = withDefaults(
  defineProps<{
    kind?: 'swirl' | 'salt' | 'grain'
    /** cream is for dark sections (e.g. salt on the dark Bite band), white a quiet accent on cream
     *  (products page swirls, like the white BaseShape) */
    color?: 'terracotta' | 'blue' | 'sage' | 'cream' | 'white'
    /** Slow rotation, for the swirl only */
    spin?: boolean
    /** sm 1.5rem, md 4rem, lg 8rem: steps far enough apart to read as a real contrast */
    size?: 'sm' | 'md' | 'lg'
  }>(),
  { kind: 'swirl', color: 'terracotta', spin: false, size: 'md' },
)

/** Pizza snail seen from above: an Archimedean spiral from the centre outwards, ~2.4 turns */
function spiral() {
  const turns = 2.4
  const points: string[] = []
  for (let deg = 0; deg <= turns * 360; deg += 8) {
    const rad = (deg * Math.PI) / 180
    const r = 3 + (31 * deg) / (turns * 360)
    points.push(`${(40 + r * Math.cos(rad)).toFixed(1)} ${(40 + r * Math.sin(rad)).toFixed(1)}`)
  }
  return `M ${points.join(' L ')}`
}

const swirl = spiral()

// Salt grains: small irregular polygons; the round line join rounds their corners
const saltGrains = [
  'M 10 14 L 19 10 L 24 18 L 17 25 L 9 22 Z',
  'M 46 8 L 55 10 L 53 18 L 44 16 Z',
  'M 30 40 L 40 36 L 44 45 L 35 51 Z',
  'M 62 46 L 69 50 L 63 56 Z',
  'M 14 60 L 22 58 L 24 66 L 17 69 L 12 66 Z',
]

// Single grain: one irregular pentagon filling the box, so its size follows the size prop
const grain = 'M 22 30 L 50 18 L 64 40 L 46 62 L 20 54 Z'

const canSpin = computed(() => props.kind === 'swirl')
</script>

<template>
  <svg
    class="base-decor"
    :class="{
      'base-decor--terracotta': color === 'terracotta',
      'base-decor--blue': color === 'blue',
      'base-decor--sage': color === 'sage',
      'base-decor--cream': color === 'cream',
      'base-decor--white': color === 'white',
      'base-decor--spin': spin && canSpin,
      'base-decor--sm': size === 'sm',
      'base-decor--lg': size === 'lg',
    }"
    viewBox="0 0 80 80"
    aria-hidden="true"
    focusable="false"
  >
    <path v-if="kind === 'swirl'" :d="swirl" class="base-decor__stroke" />
    <template v-else-if="kind === 'salt'">
      <path v-for="(d, i) in saltGrains" :key="i" :d="d" class="base-decor__grain" />
    </template>
    <path v-else :d="grain" class="base-decor__grain" />
  </svg>
</template>

<style scoped>
.base-decor {
  width: 4rem;
  height: 4rem;
  overflow: visible;
  pointer-events: none;
}

.base-decor--sm {
  width: 1.5rem;
  height: 1.5rem;
}

.base-decor--lg {
  width: 8rem;
  height: 8rem;
}

/* Same line weight at every size, like the icons: lines don't grow with the shape */
.base-decor__stroke {
  fill: none;
  stroke: var(--decor-color);
  stroke-width: var(--decor-line);
  stroke-linecap: round;
  stroke-linejoin: round;
  vector-effect: non-scaling-stroke;
}

/* Filled grain with an outline in the same colour: the round join softens the corners */
.base-decor__grain {
  fill: var(--decor-color);
  stroke: var(--decor-color);
  stroke-width: var(--decor-line);
  stroke-linejoin: round;
  vector-effect: non-scaling-stroke;
}

.base-decor--terracotta {
  --decor-color: var(--color-terracotta);
}

.base-decor--blue {
  --decor-color: var(--color-blue);
}

.base-decor--sage {
  --decor-color: var(--color-sage);
}

.base-decor--cream {
  --decor-color: var(--color-cream);
}

.base-decor--white {
  --decor-color: var(--color-white);
}

.base-decor--spin {
  animation: base-decor-spin 18s linear infinite;
}

@keyframes base-decor-spin {
  to {
    transform: rotate(360deg);
  }
}
</style>
