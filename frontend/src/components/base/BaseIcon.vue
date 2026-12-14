<script setup lang="ts">
import { computed, type SVGAttributes } from 'vue'
import type { LucideIcon } from '@lucide/vue'

/**
 * The only way to show an icon. Wraps a Lucide icon with fixed sizes and a fixed 2px line,
 * so every icon matches the 2px borders of the design system. The icon takes the current
 * text colour. Usage:
 *   import { Mail } from '@lucide/vue'
 *   <BaseIcon :icon="Mail" />
 */
const props = withDefaults(
  defineProps<{
    /** A Lucide icon component, imported from '@lucide/vue' */
    icon: LucideIcon
    /**
     * sm 16px (inline in small text), md 20px (default, buttons and text), lg 24px (standalone),
     * xl 48px (one large decorative icon, e.g. next to a modal title). xl scales its line with the icon
     * (4px), so it looks like the 24px icon enlarged; a 2px line looked too thin at that size
     */
    size?: 'sm' | 'md' | 'lg' | 'xl'
    /**
     * Only for icons that stand alone without visible text (e.g. a close button without label).
     * Without it the icon is decorative and hidden from screen readers.
     */
    label?: string
  }>(),
  { size: 'md' },
)

const pixels = { sm: 16, md: 20, lg: 24, xl: 48 } as const

const a11y = computed<SVGAttributes>(() =>
  props.label ? { role: 'img', 'aria-label': props.label } : { 'aria-hidden': true },
)
</script>

<template>
  <component
    :is="icon"
    class="base-icon"
    :size="pixels[size]"
    :stroke-width="2"
    :absolute-stroke-width="size !== 'xl'"
    v-bind="a11y"
  />
</template>

<style scoped>
.base-icon {
  display: inline-block;
  flex-shrink: 0;
  vertical-align: middle;
}
</style>
