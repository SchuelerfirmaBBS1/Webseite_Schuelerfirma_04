<script setup lang="ts">
/**
 * Small map of BBS I Lüneburg (Google Maps embed). The whole map is one link that opens Google Maps
 * in a new tab; the embed itself takes no clicks or focus. The outline follows --color-line, so it is
 * blue on light and white on dark surfaces. The parent sets the height on the root (default 150px).
 */
import { ArrowUpRight } from '@lucide/vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
</script>

<template>
  <a
    href="https://www.google.com/maps/search/?api=1&query=BBS+I+L%C3%BCneburg%2C+Spillbrunnenweg+1%2C+21337+L%C3%BCneburg"
    target="_blank"
    rel="noopener noreferrer"
    class="location-map"
    aria-label="BBS I Lüneburg auf Google Maps öffnen"
  >
    <iframe
      src="https://maps.google.com/maps?q=BBS%20I%20L%C3%BCneburg%2C%20Spillbrunnenweg%201%2C%2021337%20L%C3%BCneburg&t=&z=15&ie=UTF8&iwloc=&output=embed"
      title="Standort der BBS I Lüneburg auf Google Maps"
      loading="lazy"
      referrerpolicy="no-referrer-when-downgrade"
      tabindex="-1"
    ></iframe>
    <span class="location-map__overlay">In Google Maps öffnen <BaseIcon :icon="ArrowUpRight" size="sm" /></span>
  </a>
</template>

<style scoped>
.location-map {
  position: relative;
  display: block;
  height: 150px;
  overflow: hidden;
  border: var(--border-width) solid var(--color-line);
  border-radius: var(--radius-md);
  background: var(--color-blue);
}

.location-map iframe {
  display: block;
  width: 100%;
  height: 100%;
  border: 0;
  pointer-events: none;
}

.location-map__overlay {
  position: absolute;
  right: 0;
  bottom: 0;
  left: 0;
  padding: var(--space-xs);
  background: var(--color-ink);
  color: var(--color-white);
  font-size: var(--text-xs);
  text-align: center;
  opacity: 0;
  transition: opacity var(--duration-fast) var(--ease-out);
}

.location-map:focus-visible .location-map__overlay {
  opacity: 1;
}

@media (hover: hover) {
  .location-map:hover .location-map__overlay {
    opacity: 1;
  }
}
</style>
