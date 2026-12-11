<script setup lang="ts">
import { ChevronDown } from '@lucide/vue'
import BaseIcon from './BaseIcon.vue'

/**
 * Round chevron button that shows or hides more content below a list (e.g. more products).
 * Same look as the BaseSlider arrows. Icon only, so `label` names the action for screen readers;
 * `aria-expanded` tells whether the content is open. The chevron turns up when expanded.
 */
defineProps<{
  /** Action for screen readers, e.g. "Alle 8 Produkte zeigen" / "Weniger Produkte zeigen" */
  label: string
  /** Id of the element whose content it shows or hides */
  controls: string
}>()

const expanded = defineModel<boolean>('expanded', { default: false })
</script>

<template>
  <button
    type="button"
    class="base-expand-button"
    :class="{ 'base-expand-button--expanded': expanded }"
    :aria-expanded="expanded"
    :aria-controls="controls"
    :aria-label="label"
    @click="expanded = !expanded"
  >
    <BaseIcon :icon="ChevronDown" class="base-expand-button__icon" />
  </button>
</template>

<style scoped>
.base-expand-button {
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
  transition: background-color var(--duration-fast) var(--ease-out);
}

.base-expand-button__icon {
  transition: transform var(--duration-normal) var(--ease-out);
}

.base-expand-button--expanded .base-expand-button__icon {
  transform: rotate(180deg);
}

@media (hover: hover) {
  .base-expand-button:hover {
    background: var(--color-cream);
  }
}
</style>
