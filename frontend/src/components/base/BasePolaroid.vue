<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink, type RouteLocationRaw } from 'vue-router'
import { Images, type LucideIcon } from '@lucide/vue'
import BaseDateSticker from './BaseDateSticker.vue'
import BaseIcon from './BaseIcon.vue'
import BaseIconBadge from './BaseIconBadge.vue'
import BaseSticker from './BaseSticker.vue'

/**
 * Photo card in the look of a polaroid (prototype for Archiv and Termine): white frame, photo on
 * top, caption below. The `date` is a BaseDateSticker with its centre on the photo's bottom edge,
 * tilted against the card. With more than one photo, one more
 * sheet peeks out behind it (never more, however many photos: more looked cramped). With
 * `openLabel` the whole card is one button (e.g. to open the photos and the full text in a
 * BaseLightbox, also without photos) and the sheet moves out a little on hover. With `to` the
 * whole card is one link instead (the title is the link text, stretched over the card).
 * `muted` leaves the empty photo frame plain (no icon; slot `placeholder` can put a decoration
 * there), e.g. for a card that links on rather than shows something; `icon` puts a terracotta sticker with that icon where the date sits (the
 * "Alle Termine" card: a simplified event card, user 2026-12-17).
 */
const props = withDefaults(
  defineProps<{
    title: string
    /** Photo URL; without it a cream area with an icon stands in */
    src?: string
    alt?: string
    /** Day as ISO date ("2026-12-17"), shown as day and short month on the sticker */
    date?: string
    /** Short text below the meta slot, cut after three lines */
    description?: string
    /** Number of photos: from 2 on, one sheet peeks out behind the card */
    photoCount?: number
    /** Rotation of the whole card */
    tilt?: 'none' | 'left' | 'right'
    /** Heading level inside the page outline */
    level?: 2 | 3 | 4
    /** Accessible name of the button over the card; without it the card is not clickable */
    openLabel?: string
    /** Internal route: the whole card links there (instead of `openLabel`) */
    to?: RouteLocationRaw
    /** Without `src`: an empty cream frame, without the image icon */
    muted?: boolean
    /** Instead of a date: a terracotta sticker with this icon, same place and size (decorative) */
    icon?: LucideIcon
  }>(),
  { alt: '', photoCount: 1, tilt: 'none', level: 3, muted: false },
)

const emit = defineEmits<{ open: [] }>()

const stacked = computed(() => props.photoCount > 1)

</script>

<template>
  <article
    class="base-polaroid"
    :class="{
      'base-polaroid--left': tilt === 'left',
      'base-polaroid--right': tilt === 'right',
      'base-polaroid--interactive': openLabel || to,
      'base-polaroid--link': to,
    }"
  >
    <span v-if="stacked" class="base-polaroid__sheet" aria-hidden="true"></span>

    <div class="base-polaroid__front">
      <div class="base-polaroid__photo" :class="{ 'base-polaroid__photo--muted': muted && !src }">
        <img v-if="src" :src="src" :alt="alt" loading="lazy" />
        <slot v-else-if="muted" name="placeholder" />
        <BaseIconBadge v-else :icon="Images" size="lg" />
      </div>

      <div class="base-polaroid__caption" :class="{ 'base-polaroid__caption--stacked': icon && !date }">
        <span v-if="icon && !date" class="base-polaroid__badge" aria-hidden="true">
          <BaseSticker tone="terracotta" :tilt="tilt === 'left' ? 'right' : 'left'" class="base-polaroid__icon-sticker">
            <BaseIcon :icon="icon" size="lg" />
          </BaseSticker>
        </span>
        <BaseDateSticker
          v-else-if="date"
          :date="date"
          :tilt="tilt === 'left' ? 'right' : 'left'"
          class="base-polaroid__badge"
        />
        <div class="base-polaroid__text">
          <component :is="`h${level}`" class="base-polaroid__title">
            <RouterLink v-if="to" :to="to" class="base-polaroid__link">{{ title }}</RouterLink>
            <template v-else>{{ title }}</template>
          </component>
          <div v-if="$slots.default" class="base-polaroid__meta">
            <slot />
          </div>
          <p v-if="description" class="base-polaroid__description">{{ description }}</p>
        </div>
      </div>
    </div>

    <button
      v-if="openLabel && !to"
      type="button"
      class="base-polaroid__open"
      :aria-label="openLabel"
      @click="emit('open')"
    ></button>
  </article>
</template>

<style scoped>
.base-polaroid {
  position: relative;
  isolation: isolate;
  color: var(--color-ink);
  transition: transform var(--duration-normal) var(--ease-out);
}

.base-polaroid--left {
  transform: rotate(-2deg);
}

.base-polaroid--right {
  transform: rotate(1.5deg);
}

/* Front sheet and the sheets behind share the paper look */
.base-polaroid__front,
.base-polaroid__sheet {
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
}

.base-polaroid__front {
  position: relative;
  display: flex;
  flex-direction: column;
  height: 100%;
  padding: var(--space-sm) var(--space-sm) 0;
}

/* Sheet behind: the same size, turned a little around its centre and pushed right, so it peeks
   out on the right. Not around a corner: then tall cards (long descriptions) swing far out and
   reach the next card */
.base-polaroid__sheet {
  position: absolute;
  z-index: -1;
  inset: 0;
  transform: translate(0.375rem, 0.25rem) rotate(2.5deg);
  transition: transform var(--duration-normal) var(--ease-out);
}

.base-polaroid__photo {
  display: grid;
  place-items: center;
  aspect-ratio: 4 / 3;
  overflow: hidden;
  border-radius: var(--radius-sm);
  background: var(--color-cream);
}

.base-polaroid__photo img {
  display: block;
  width: 100%;
  height: 100%;
  object-fit: cover;
}

/* The thick polaroid bottom: badge on the left, text beside it */
.base-polaroid__caption {
  display: flex;
  flex: 1;
  gap: var(--space-sm);
  padding: var(--space-sm) var(--space-xs) var(--space-md);
}

/* Centre of the badge on the photo's bottom edge (styleguide: accents overlap exactly on an edge) */
.base-polaroid__badge {
  flex-shrink: 0;
  align-self: flex-start;
  /* Up by half its height plus the caption's top padding: its centre lands on the photo edge */
  transform: translateY(calc(-50% - var(--space-sm)));
}

.base-polaroid__text {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  min-width: 0;
}

/* One terracotta block (user 2026-12-17: no separate shadow edge): the shadow layer is hidden and
   the sticker instead grows by the shadow distance, so it covers the same area as a date sticker
   with its shadow. Deliberate exception from the sticker look */
.base-polaroid__icon-sticker {
  --border: var(--border-width) solid var(--color-terracotta);
  --sticker-shadow: transparent;

  display: inline-grid;
  place-items: center;
  min-width: calc(var(--text-xl) + var(--space-sm) * 2 + var(--shadow-distance));
  min-height: var(--icon-sticker-height);
}

/* With the icon sticker (the "Alle Termine" card) the text starts below it, not beside it
   (user 2026-12-17). The sticker is moved up by half its height plus the caption padding, so the
   text is pulled up by the same amount and keeps the usual gap below the sticker */
.base-polaroid__caption--stacked {
  --icon-sticker-height: calc(
    var(--text-xl) + var(--text-xs) + var(--space-xs) * 2 + var(--border-width) * 2 + var(--shadow-distance)
  );

  flex-direction: column;
}

.base-polaroid__caption--stacked .base-polaroid__text {
  margin-top: calc(-0.5 * var(--icon-sticker-height) - var(--space-sm));
}

.base-polaroid__title {
  font-size: var(--text-lg);
}

.base-polaroid__meta {
  font-size: var(--text-sm);
}

.base-polaroid__description {
  display: -webkit-box;
  overflow: hidden;
  -webkit-box-orient: vertical;
  -webkit-line-clamp: 3;
  line-clamp: 3;
  font-size: var(--text-sm);
}

/* Clickable: one button over the whole card */
/* Empty frame (muted): plain cream, the page colour (user 2026-12-17: grey looked bad). Unlike
   an event without photos it shows no icon, so it reads as "nothing to show here" */
.base-polaroid__photo--muted {
  background: var(--color-cream);
}

/* Linked card: the title link's hit area covers the whole card, like BaseCard */
.base-polaroid__link {
  color: inherit;
  text-decoration: none;
}

.base-polaroid__link::after {
  position: absolute;
  z-index: 1;
  inset: 0;
  border-radius: var(--radius-organic);
  content: '';
}

.base-polaroid__link:focus-visible {
  box-shadow: none;
}

.base-polaroid--link:has(.base-polaroid__link:focus-visible) .base-polaroid__front {
  box-shadow: var(--focus-ring);
}

.base-polaroid__open {
  position: absolute;
  z-index: 1;
  inset: 0;
  padding: 0;
  border: 0;
  border-radius: var(--radius-organic);
  background: transparent;
  cursor: zoom-in;
}

@media (hover: hover) {
  .base-polaroid--interactive:hover {
    transform: translateY(-4px) rotate(0deg);
  }

  /* Only a little further out than at rest, so it never reaches the card next to it */
  .base-polaroid--interactive:hover .base-polaroid__sheet {
    transform: translate(0.5rem, 0.25rem) rotate(3.5deg);
  }
}
</style>
