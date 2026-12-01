<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink, type RouteLocationRaw } from 'vue-router'
import { ArrowRight, type LucideIcon } from '@lucide/vue'
import BaseIcon from './BaseIcon.vue'
import BaseIconBadge from './BaseIconBadge.vue'

/**
 * Content card: optional media on top (slot `media`), a tag, title, text (default slot)
 * and an optional footer (slot `footer`, e.g. a tag).
 * With `to` or `href` the whole card is one link: the title is the link text and its hit
 * area is stretched over the card, so screen readers hear one clear link. Then the card
 * lifts on hover, the photo zooms slightly and an arrow follows the title. Never put another
 * link or button inside a linked card.
 * Without a photo, `icon` shows a blue icon badge on a cream area in the media place,
 * so cards with and without photos keep the same shape.
 */
const props = withDefaults(
  defineProps<{
    title: string
    /** Small label above the title */
    tag?: string
    /** Heading level inside the page outline */
    level?: 2 | 3 | 4
    /** Lift with a hard shadow on hover without a link of its own (prefer `to`/`href`) */
    interactive?: boolean
    /** Internal route: the whole card links there */
    to?: RouteLocationRaw
    /** Anchor or URL: the whole card links there */
    href?: string
    /** Lucide icon shown on a cream area instead of a photo (ignored when slot media is used) */
    icon?: LucideIcon
  }>(),
  { level: 3, interactive: false },
)

const link = computed(() => {
  if (props.to) return { is: RouterLink, attrs: { to: props.to } }
  if (props.href) return { is: 'a', attrs: { href: props.href } }
  return null
})
</script>

<template>
  <article
    class="base-card"
    :class="{ 'base-card--interactive': interactive || link, 'base-card--link': link }"
  >
    <div v-if="$slots.media" class="base-card__media">
      <slot name="media" />
    </div>
    <div v-else-if="icon" class="base-card__media base-card__media--icon">
      <BaseIconBadge :icon="icon" size="lg" />
    </div>

    <div class="base-card__body">
      <p v-if="tag" class="base-card__tag">{{ tag }}</p>
      <component :is="`h${level}`" class="base-card__title">
        <component :is="link.is" v-if="link" v-bind="link.attrs" class="base-card__link">
          {{ title }}<BaseIcon :icon="ArrowRight" class="base-card__arrow" />
        </component>
        <template v-else>{{ title }}</template>
      </component>
      <div v-if="$slots.default" class="base-card__text">
        <slot />
      </div>
    </div>

    <footer v-if="$slots.footer" class="base-card__footer">
      <slot name="footer" />
    </footer>
  </article>
</template>

<style scoped>
.base-card {
  position: relative;
  display: flex;
  flex-direction: column;
  overflow: hidden;
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
  /* The card is always a white surface, also inside dark sections */
  color: var(--color-ink);
  transition:
    transform var(--duration-normal) var(--ease-out),
    box-shadow var(--duration-normal) var(--ease-out);
}

@media (hover: hover) {
  .base-card--interactive:hover {
    transform: translate(-4px, -4px);
    box-shadow: var(--shadow-offset) var(--shadow-color);
  }
}

.base-card__media {
  overflow: hidden;
  border-bottom: var(--border);
}

.base-card__media--icon {
  display: grid;
  place-items: center;
  aspect-ratio: 4 / 3;
  background: var(--color-cream);
}

/* Linked card: the title link's hit area covers the whole card */
.base-card__link {
  color: inherit;
  text-decoration: none;
}

.base-card__link::after {
  position: absolute;
  z-index: 1;
  inset: 0;
  content: '';
}

/* The focus ring goes around the whole card, not just the title text */
.base-card__link:focus-visible {
  box-shadow: none;
}

.base-card--link:has(.base-card__link:focus-visible) {
  box-shadow: var(--focus-ring);
}

.base-card__arrow {
  display: inline-block;
  margin-left: var(--space-xs);
  vertical-align: middle;
  transition: transform var(--duration-normal) var(--ease-out);
}

.base-card__media :deep(img) {
  transition: transform var(--duration-normal) var(--ease-out);
}

@media (hover: hover) {
  .base-card--link:hover .base-card__arrow {
    transform: translateX(var(--space-xs));
  }

  .base-card--link:hover .base-card__media :deep(img) {
    transform: scale(1.03);
  }
}

/* Media in a card fills the top edge without its own frame */
.base-card__media :deep(.base-image) {
  border-radius: 0;
  box-shadow: none;
}

.base-card__body {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: var(--space-xs);
  padding: var(--space-md);
}

.base-card__tag {
  color: var(--color-ink);
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
  text-transform: uppercase;
}

.base-card__title {
  font-size: var(--text-lg);
}

.base-card__text {
  color: var(--color-ink);
  font-size: var(--text-sm);
}

.base-card__footer {
  padding: 0 var(--space-md) var(--space-md);
}
</style>
