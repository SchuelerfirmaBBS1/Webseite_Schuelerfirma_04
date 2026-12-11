<script setup lang="ts">
import logoText from '@/assets/brand/logo-text-light.svg'
import { ArrowUpRight } from '@lucide/vue'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
</script>

<template>
  <footer class="site-footer">
    <div class="footer-inner">

      <!-- Brand row: logo, pitch and the team login -->
      <div class="footer-brand">
        <!-- Logo: text version, light for the dark footer (styleguide logo rules) -->
        <RouterLink to="/" class="footer-logo">
          <img :src="logoText" alt="PRINT&BITE – Startseite" />
        </RouterLink>

        <p class="footer-description">
          Kreative Ideen. Nachhaltige Produkte. Echter Genuss.
          Wir verbinden moderne Technik, kreatives Handwerk
          und gemeinsames Engagement.
        </p>

        <BaseButton variant="secondary" size="sm" to="/admin/login" class="footer-login">
          Team-Login
        </BaseButton>
      </div>

      <!-- Links and location -->
      <div class="footer-top">

        <!-- Link groups -->
        <div class="footer-link-group footer-link-group--discover">
          <h3 class="footer-label">Entdecken</h3>

          <nav class="footer-nav" aria-label="Footer-Navigation">
            <RouterLink to="/">Startseite</RouterLink>
            <RouterLink to="/produkte">Produkte</RouterLink>
            <RouterLink to="/termine">Termine</RouterLink>
            <RouterLink to="/archiv">Archiv</RouterLink>
            <RouterLink to="/ueber-uns">Über uns</RouterLink>
            <RouterLink to="/kontakt">Kontakt</RouterLink>
          </nav>
        </div>

        <div class="footer-link-group footer-link-group--legal">
          <h3 class="footer-label">Rechtliches</h3>

          <nav class="footer-nav" aria-label="Rechtliche Informationen">
            <RouterLink to="/impressum">Impressum</RouterLink>
            <RouterLink to="/datenschutz">Datenschutz</RouterLink>
          </nav>
        </div>

        <!-- Location -->
        <div class="footer-location">
          <div class="location-info">
            <h3 class="footer-label">Hier findest du uns</h3>

            <p class="footer-school-name">BBS I Lüneburg</p>
            <p>Spillbrunnenweg 1</p>
            <p>21337 Lüneburg</p>

            <BaseButton
              variant="text"
              size="sm"
              href="https://www.google.com/maps/dir/?api=1&destination=BBS+I+L%C3%BCneburg%2C+Spillbrunnenweg+1%2C+21337+L%C3%BCneburg"
              target="_blank"
              rel="noopener noreferrer"
              class="route-link"
            >
              Route planen
            </BaseButton>
          </div>

          <a
            href="https://www.google.com/maps/search/?api=1&query=BBS+I+L%C3%BCneburg%2C+Spillbrunnenweg+1%2C+21337+L%C3%BCneburg"
            target="_blank"
            rel="noopener noreferrer"
            class="footer-map"
            aria-label="BBS I Lüneburg auf Google Maps öffnen"
          >
            <iframe
              src="https://maps.google.com/maps?q=BBS%20I%20L%C3%BCneburg%2C%20Spillbrunnenweg%201%2C%2021337%20L%C3%BCneburg&t=&z=15&ie=UTF8&iwloc=&output=embed"
              title="Standort der BBS I Lüneburg auf Google Maps"
              loading="lazy"
              referrerpolicy="no-referrer-when-downgrade"
              tabindex="-1"
            ></iframe>
            <span class="map-overlay">In Google Maps öffnen <BaseIcon :icon="ArrowUpRight" size="sm" /></span>
          </a>
        </div>

      </div>

      <!-- Copyright -->
      <div class="footer-bottom">
        <p>© 2026 PRINT&BITE · HA26B</p>
        <p>Ein Schülerunternehmen der BBS I Lüneburg</p>
      </div>

    </div>
  </footer>
</template>

<style scoped>
/* Built on the design tokens (see /styleguide); dark surface, so shadows are terracotta */
.site-footer {
  --shadow-color: var(--color-terracotta);
  --color-fg: var(--color-white);
  --color-bg: var(--color-ink);
  --color-line: var(--color-white);
  --color-highlight: var(--color-terracotta);
  --footer-line: 1px solid color-mix(in srgb, var(--color-white) 15%, transparent);

  padding: var(--space-xl) 0 var(--space-md);
  background: var(--color-ink);
  color: var(--color-white);
  font-size: var(--text-sm);
}

/* Same container as BaseSection and the header */
.footer-inner {
  max-width: var(--container-width);
  margin: 0 auto;
  padding: 0 var(--container-padding);
}

/* Mobile first: both link groups side by side, location below.
   From 48rem links and location in one row */
.footer-top {
  display: grid;
  grid-template-areas:
    'discover legal'
    'location location';
  grid-template-columns: 1fr 1fr;
  align-items: start;
  gap: var(--space-lg);
  padding-bottom: var(--space-lg);
}

.footer-link-group--discover {
  grid-area: discover;
}

.footer-link-group--legal {
  grid-area: legal;
}

/* Brand row: logo, pitch and login stacked on phones, side by side from 48rem.
   The line below separates it from the links */
.footer-brand {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-md);
  margin-bottom: var(--space-lg);
  padding-bottom: var(--space-lg);
  border-bottom: var(--footer-line);
}

.footer-logo {
  display: block;
  width: 180px;
}

.footer-logo img {
  display: block;
  width: 100%;
  height: auto;
}

.footer-description {
  max-width: 28rem;
}

/* Small uppercase labels, terracotta on the dark surface */
.footer-label {
  margin-bottom: var(--space-sm);
  color: var(--color-terracotta);
  font-family: var(--font-body), sans-serif;
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
  text-transform: uppercase;
}

/* Location */
.footer-location {
  display: grid;
  grid-area: location;
  grid-template-columns: 1fr;
  align-items: start;
  gap: var(--space-lg);
}

.footer-school-name {
  font-weight: var(--weight-bold);
}

.route-link {
  margin-top: var(--space-sm);
}

/* Map */
.footer-map {
  position: relative;
  display: block;
  height: 150px;
  overflow: hidden;
  border: 2px solid var(--color-white);
  border-radius: var(--radius-md);
  background: var(--color-blue);
}

.footer-map iframe {
  display: block;
  width: 100%;
  height: 100%;
  border: 0;
  pointer-events: none;
}

.map-overlay {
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

.footer-map:focus-visible .map-overlay {
  opacity: 1;
}

/* Link groups: label with the links stacked below, each link a full 44px tap area */
.footer-nav {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
}

.footer-nav a {
  display: inline-flex;
  align-items: center;
  min-height: var(--tap-min);
  color: var(--color-white);
  text-decoration: none;
  text-underline-offset: 0.3em;
}

/* Copyright: stacked on phones, one row from 48rem */
.footer-bottom {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  justify-content: space-between;
  gap: var(--space-sm);
  padding-top: var(--space-md);
  border-top: var(--footer-line);
  font-size: var(--text-xs);
}

@media (hover: hover) {
  .footer-map:hover .map-overlay {
    opacity: 1;
  }

  .footer-nav a:hover {
    color: var(--color-white);
    text-decoration: underline;
    text-decoration-color: var(--color-terracotta);
  }
}

/* Tablet: brand row side by side (login on the right), links and location in one row */
@media (min-width: 48rem) {
  .footer-brand {
    flex-direction: row;
    align-items: center;
    gap: var(--space-lg);
  }

  .footer-logo {
    flex-shrink: 0;
    width: 200px;
  }

  .footer-login {
    flex-shrink: 0;
    margin-left: auto;
  }

  .footer-top {
    grid-template-areas: 'discover legal location';
    grid-template-columns: auto auto 1fr;
  }

  .footer-location {
    grid-template-columns: 0.8fr 1.2fr;
  }

  .footer-bottom {
    flex-direction: row;
    align-items: center;
  }
}

/* Desktop with a mouse: no 44px touch target needed, so the stacked links sit closer
   (32px each). Touch screens of any width keep the 44px links */
@media (min-width: 64rem) and (pointer: fine) {
  .footer-nav a {
    min-height: 2rem;
  }
}

/* Desktop: wider logo and map, the location gets the most room */
@media (min-width: 64rem) {
  .footer-logo {
    width: 220px;
  }

  .footer-top {
    grid-template-columns: 1fr 1fr 2fr;
  }

  .footer-map {
    height: 165px;
  }
}
</style>
