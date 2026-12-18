<script setup lang="ts">
/**
 * Main navigation as a bar at the bottom of the screen on phones (below 48rem), where the thumb
 * reaches it; the header then only keeps logo, theme toggle and the Kontakt button. From 48rem the
 * links are back in the header and this bar is hidden.
 * The spacer keeps the end of the page (footer) from disappearing behind the fixed bar.
 */
import { CalendarDays, House, Images, Package, Users } from '@lucide/vue'
import BaseIcon from '@/components/base/BaseIcon.vue'

const links = [
  { to: '/', label: 'Start', icon: House },
  { to: '/produkte', label: 'Produkte', icon: Package },
  { to: '/termine', label: 'Termine', icon: CalendarDays },
  { to: '/archiv', label: 'Archiv', icon: Images },
  { to: '/ueber-uns', label: 'Über uns', icon: Users },
]
</script>

<template>
  <div class="bottom-nav-spacer" aria-hidden="true"></div>

  <nav class="bottom-nav" aria-label="Hauptnavigation">
    <RouterLink v-for="link in links" :key="link.to" :to="link.to" class="bottom-nav__link">
      <BaseIcon :icon="link.icon" />
      <span class="bottom-nav__label">{{ link.label }}</span>
    </RouterLink>
  </nav>
</template>

<style scoped>
/* Height of the bar without the safe area (home indicator on iPhones) */
.bottom-nav,
.bottom-nav-spacer {
  --bottom-nav-height: 4rem;
}

.bottom-nav-spacer {
  height: calc(var(--bottom-nav-height) + env(safe-area-inset-bottom, 0px));
}

/* Dark like the header; five equal columns */
.bottom-nav {
  position: fixed;
  right: 0;
  bottom: 0;
  left: 0;
  z-index: 100;
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  min-height: var(--bottom-nav-height);
  padding-bottom: env(safe-area-inset-bottom, 0px);
  border-top: 1px solid color-mix(in srgb, var(--color-white) 12%, transparent);
  background: var(--color-ink);
  color: var(--color-white);
}

/* Icon above a short label, the whole column is the tap area */
.bottom-nav__link {
  position: relative;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 0.25rem;
  min-height: var(--tap-min);
  color: var(--color-white);
  text-decoration: none;
}

/* --text-xs is reserved for bold uppercase labels; here the bold small label is the usual
   pattern of bottom bars and keeps "Produkte" in one line on 320px phones (deliberate exception) */
.bottom-nav__label {
  font-family: var(--font-body), sans-serif;
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  line-height: 1;
}

/* Active page: terracotta, with a short bar on top (like the underline in the header) */
.bottom-nav__link[aria-current='page'] {
  color: var(--color-terracotta);
}

.bottom-nav__link::before {
  position: absolute;
  top: 0;
  left: 50%;
  width: 1.5rem;
  height: 2px;
  background: var(--color-terracotta);
  content: '';
  transform: translateX(-50%) scaleX(0);
  transition: transform var(--duration-normal) var(--ease-out);
}

.bottom-nav__link[aria-current='page']::before {
  transform: translateX(-50%) scaleX(1);
}

.bottom-nav__link:focus-visible {
  box-shadow: inset 0 0 0 2px var(--color-white);
}

/* From 48rem the links are in the header again */
@media (min-width: 48rem) {
  .bottom-nav,
  .bottom-nav-spacer {
    display: none;
  }
}

@media (prefers-reduced-motion: reduce) {
  .bottom-nav__link::before {
    transition: none;
  }
}
</style>
