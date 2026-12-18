<script setup lang="ts">
import { computed } from 'vue'
import { MAX_DEPTH, depthZone } from './useQuiz'

/**
 * Progress of the water quiz as a dive: a buoy sinks from the surface towards the Challenger Deep.
 * Horizontal above the question on phones, vertical beside it from 48rem.
 */
const props = defineProps<{
  /** 0 (start) to 1 (all questions answered) */
  progress: number
}>()

const metres = computed(() => Math.round(props.progress * MAX_DEPTH))
const depth = computed(() => `${metres.value.toLocaleString('de-DE')} m`)
</script>

<template>
  <div class="depth-gauge" role="group" aria-label="Fortschritt als Tauchtiefe">
    <span class="depth-gauge__label">Tauchtiefe</span>
    <div class="depth-gauge__column" aria-hidden="true">
      <span class="depth-gauge__buoy"></span>
    </div>
    <span class="depth-gauge__depth">{{ depth }}</span>
    <span class="depth-gauge__zone">{{ depthZone(metres) }}</span>
  </div>
</template>

<style scoped>
/* Phones: one row, label and depth beside a horizontal column */
.depth-gauge {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  grid-template-areas:
    'label column depth'
    'zone zone zone';
  align-items: center;
  gap: var(--space-xs) var(--space-sm);
  color: var(--color-ink);
  font-family: var(--font-body), sans-serif;
  text-align: center;
}

.depth-gauge__label {
  grid-area: label;
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
  text-transform: uppercase;
}

.depth-gauge__column {
  position: relative;
  grid-area: column;
  height: 0.875rem;
  border-radius: var(--radius-pill);
  background: linear-gradient(90deg, var(--color-white), var(--color-blue));
  box-shadow: inset 0 0 0 var(--border-width) var(--color-blue);
}

.depth-gauge__buoy {
  position: absolute;
  top: 50%;
  left: calc(v-bind('props.progress') * 100%);
  width: 1.75rem;
  height: 1.75rem;
  border: 3px solid var(--color-white);
  border-radius: 50%;
  background: var(--color-terracotta);
  transform: translate(-50%, -50%);
  transition:
    left var(--duration-normal) var(--ease-out),
    top var(--duration-normal) var(--ease-out);
}

.depth-gauge__depth {
  grid-area: depth;
  font-size: var(--text-md);
  font-weight: var(--weight-bold);
  font-variant-numeric: tabular-nums;
}

.depth-gauge__zone {
  grid-area: zone;
  font-size: var(--text-sm);
  hyphens: manual;
}

/* From 48rem: vertical column beside the question */
@media (min-width: 48rem) {
  .depth-gauge {
    display: flex;
    flex-direction: column;
    align-items: center;
    width: 6rem;
  }

  .depth-gauge__column {
    width: 0.875rem;
    height: 20rem;
    margin: var(--space-sm) 0;
    background: linear-gradient(180deg, var(--color-white), var(--color-blue));
  }

  .depth-gauge__buoy {
    top: calc(v-bind('props.progress') * 100%);
    left: 50%;
  }
}
</style>
