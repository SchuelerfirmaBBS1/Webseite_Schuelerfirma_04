<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink, type RouteLocationRaw } from 'vue-router'
import { ArrowRight } from '@lucide/vue'
import BaseCurlArrow from './BaseCurlArrow.vue'
import BaseIcon from './BaseIcon.vue'

/**
 * The one button of the site. Renders a RouterLink (`to`), a plain link (`href`)
 * or a <button>, so links and actions look the same.
 */
const props = withDefaults(
  defineProps<{
    /** primary: main action; accent: playful call-to-action; secondary: outlined; text: inline link style */
    variant?: 'primary' | 'accent' | 'secondary' | 'text'
    size?: 'sm' | 'md'
    /** Internal route; renders a RouterLink */
    to?: RouteLocationRaw
    /** External or anchor link; renders an <a> */
    href?: string
    /** Native button type when rendered as <button> */
    type?: 'button' | 'submit' | 'reset'
    disabled?: boolean
    /** Shows a busy state and blocks clicks, e.g. while a form submits */
    loading?: boolean
    /** Show the plain trailing arrow (Lucide) */
    arrow?: boolean
    /** Show our curl arrow instead (rolled up like a pizza snail, stretches out on hover).
     *  Sparingly: only on a link that stands alone, never in header or footer, never on cards
     *  or sliders. Only for secondary and text buttons: primary/accent already press in on
     *  hover, two motions at once is too much, so they always show the plain arrow. */
    curl?: boolean
  }>(),
  {
    variant: 'primary',
    size: 'md',
    type: 'button',
    disabled: false,
    loading: false,
    arrow: false,
    curl: false,
  },
)

const inactive = computed(() => props.disabled || props.loading)

/** The curl only where the button itself does not move on hover (see the curl prop) */
const showCurl = computed(
  () => props.curl && !props.loading && (props.variant === 'secondary' || props.variant === 'text'),
)
const showArrow = computed(() => !showCurl.value && (props.arrow || props.curl) && !props.loading)

// One element for all three cases; a disabled or loading link falls back to a disabled button
const element = computed(() => {
  if (props.to && !inactive.value) return { is: RouterLink, attrs: { to: props.to } }
  if (props.href && !inactive.value) return { is: 'a', attrs: { href: props.href } }
  return {
    is: 'button',
    attrs: { type: props.type, disabled: inactive.value, 'aria-busy': props.loading || undefined },
  }
})
</script>

<template>
  <component
    :is="element.is"
    v-bind="element.attrs"
    class="base-button"
    :class="{
      'base-button--primary': variant === 'primary',
      'base-button--accent': variant === 'accent',
      'base-button--secondary': variant === 'secondary',
      'base-button--text': variant === 'text',
      'base-button--md': size === 'md',
      'base-button--sm': size === 'sm',
      'is-inactive': inactive,
      'tap-target': size === 'sm' || variant === 'text',
    }"
  >
    <span v-if="loading" class="base-button__spinner" aria-hidden="true"></span>
    <slot />
    <BaseCurlArrow v-if="showCurl" class="base-button__curl" />
    <BaseIcon v-else-if="showArrow" :icon="ArrowRight" :size="size" class="base-button__arrow" />
  </component>
</template>

<style scoped>
.base-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: var(--space-xs);
  border: 2px solid transparent;
  border-radius: var(--radius-pill);
  font-family: var(--font-body), sans-serif;
  font-weight: var(--weight-bold);
  line-height: 1.2;
  text-decoration: none;
  cursor: pointer;
  transition:
    transform var(--duration-fast) var(--ease-out),
    box-shadow var(--duration-fast) var(--ease-out),
    background-color var(--duration-normal) var(--ease-out),
    color var(--duration-normal) var(--ease-out);
}

.base-button--md {
  min-height: 48px;
  padding: 0 var(--space-md);
  font-size: var(--text-md);
}

.base-button--sm {
  min-height: 36px;
  padding: 0 var(--space-sm);
  font-size: var(--text-sm);
}

/* Primary and accent carry the hard offset shadow and "press in" on hover (pointer
   devices) and while pressed (also touch, as tap feedback) */
.base-button--primary,
.base-button--accent {
  box-shadow: var(--shadow-offset) var(--button-shadow);
}

.base-button--primary:active,
.base-button--accent:active {
  transform: translate(4px, 4px);
  box-shadow: var(--shadow-offset-pressed) var(--button-shadow);
}

@media (hover: hover) {
  .base-button--primary:hover,
  .base-button--accent:hover {
    transform: translate(4px, 4px);
    box-shadow: var(--shadow-offset-pressed) var(--button-shadow);
  }
}

/* Blue surface, so the shadow switches to terracotta */
.base-button--primary {
  --button-shadow: var(--color-terracotta);

  background: var(--color-blue);
  color: var(--color-white);
}

@media (hover: hover) {
  .base-button--primary:hover {
    color: var(--color-white);
  }
}

/* Terracotta surface, so the shadow is always blue (also on dark sections) */
.base-button--accent {
  --button-shadow: var(--color-blue);

  background: var(--color-terracotta);
  color: var(--color-ink);
}

@media (hover: hover) {
  .base-button--accent:hover {
    color: var(--color-ink);
  }
}

/* Secondary: outlined, fills on hover. Outline blue with ink text on light surfaces,
   white on dark ones (via --color-line / --color-fg / --color-bg) */
.base-button--secondary {
  border-color: var(--color-line);
  background: transparent;
  color: var(--color-fg);
}

@media (hover: hover) {
  .base-button--secondary:hover {
    background: var(--color-line);
    color: var(--color-bg);
  }
}

/* Text: inline link with an underline that grows; takes the surrounding text colour,
   so it works on light and dark surfaces */
.base-button--text {
  min-height: auto;
  padding: 0;
  border-radius: 0;
  background:
    linear-gradient(var(--color-terracotta), var(--color-terracotta)) left bottom / 0 2px
    no-repeat;
  color: inherit;
  transition: background-size var(--duration-normal) var(--ease-out);
}

@media (hover: hover) {
  .base-button--text:hover {
    background-size: 100% 2px;
    color: inherit;
  }
}

.base-button__arrow {
  transition: transform var(--duration-normal) var(--ease-out);
}

@media (hover: hover) {
  .base-button:hover .base-button__arrow {
    transform: translateX(4px);
  }
}

/* The curl arrow is taller than the text; the negative margin keeps the button height */
.base-button__curl {
  margin-block: -0.5em;
}

.base-button.is-inactive {
  opacity: 0.55;
  cursor: not-allowed;
  transform: none;
}

.base-button__spinner {
  width: 1em;
  height: 1em;
  border: 2px solid currentColor;
  border-right-color: transparent;
  border-radius: 50%;
  animation: base-button-spin 0.8s linear infinite;
}

@keyframes base-button-spin {
  to {
    transform: rotate(360deg);
  }
}
</style>
