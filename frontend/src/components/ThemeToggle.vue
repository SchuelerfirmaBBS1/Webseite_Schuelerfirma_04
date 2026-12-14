<script setup lang="ts">
import { ref } from 'vue'
import { MoonStar, Sun } from '@lucide/vue'
import BaseIcon from '@/components/base/BaseIcon.vue'

/**
 * Light/dark mode button, built like the language switch: one icon is visible and shows
 * the mode you switch to (moon with star in light mode, sun in dark mode); a click swaps it.
 * TODO: only switches its own state so far; wire it to a real dark theme
 * (e.g. a data-theme attribute with dark token values) once that exists.
 */
const isDark = ref(false)
</script>

<template>
  <button
    type="button"
    class="theme-toggle tap-target"
    :aria-label="isDark ? 'Hellen Modus aktivieren' : 'Dunklen Modus aktivieren'"
    :aria-pressed="isDark"
    @click="isDark = !isDark"
  >
    <!-- Sun in dark mode, moon with star in light mode. The sun has little visual mass,
         so it is one size step larger to look as big as the moon (optical correction) -->
    <BaseIcon v-if="isDark" :icon="Sun" size="md" />
    <BaseIcon v-else :icon="MoonStar" size="sm" />
  </button>
</template>

<style scoped>
/* Same look as the language switch: outlined circle in the surface colour, fills on hover */
.theme-toggle {
  display: grid;
  place-items: center;
  flex-shrink: 0;
  width: 36px;
  height: 36px;
  padding: 0;
  border: 2px solid var(--color-fg);
  border-radius: 50%;
  background: transparent;
  color: var(--color-fg);
  cursor: pointer;
  transition:
    background-color var(--duration-normal) var(--ease-out),
    color var(--duration-normal) var(--ease-out);
}

@media (hover: hover) {
  .theme-toggle:hover {
    background: var(--color-fg);
    color: var(--color-bg);
  }
}
</style>
