<script setup lang="ts">
import logoText from '@/assets/brand/logo-text-light.svg'
import BaseButton from '@/components/base/BaseButton.vue'
</script>

<template>
  <header class="header">
    <div class="header-inner">

      <!-- Brand -->
      <!-- Logo: text version, light for the dark header (styleguide logo rules) -->
      <RouterLink to="/" class="brand">
        <img :src="logoText" alt="PRINT&BITE – Startseite" class="brand-wordmark" />
      </RouterLink>

      <!-- Navigation and actions. On phones the links move to the bottom bar (AppBottomNav);
           logo and Kontakt stay up here -->
      <div class="header-menu">
        <nav class="navigation" aria-label="Hauptnavigation">
          <RouterLink to="/" class="nav-link">
            Startseite
          </RouterLink>

          <RouterLink to="/produkte" class="nav-link">
            Produkte
          </RouterLink>

          <RouterLink to="/termine" class="nav-link">
            Termine
          </RouterLink>

          <RouterLink to="/archiv" class="nav-link">
            Archiv
          </RouterLink>

          <RouterLink to="/ueber-uns" class="nav-link">
            Über uns
          </RouterLink>
        </nav>

        <div class="header-actions">
          <BaseButton variant="secondary" size="sm" to="/kontakt">
            Kontakt
          </BaseButton>
          <!-- The light/dark toggle (ThemeToggle.vue) is hidden until dark mode exists -->
        </div>
      </div>

    </div>
  </header>
</template>

<style scoped>
/* Built on the design tokens (see /styleguide); dark surface, so shadows are terracotta */
.header {
  --shadow-color: var(--color-terracotta);
  --color-fg: var(--color-white);
  --color-bg: var(--color-ink);
  --color-line: var(--color-white);
  --color-highlight: var(--color-terracotta);

  position: sticky;
  top: 0;
  z-index: 100;
  width: 100%;
  border-bottom: 1px solid color-mix(in srgb, var(--color-white) 12%, transparent);
  background: var(--color-ink);
  color: var(--color-white);
}

/* Same container as BaseSection, so logo and content line up.
   Phones: logo left, Kontakt right, one row (links are in the bottom bar).
   From 48rem: logo above a centred, wrapping navigation; one row from 64rem */
.header-inner {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-sm);
  max-width: var(--container-width);
  margin: 0 auto;
  padding: var(--space-xs) var(--container-padding);
}

/* 160px is the logo's minimum width; the flex basis lets it shrink on very small phones
   rather than push Kontakt off the screen */
.brand {
  flex: 0 1 160px;
  min-width: 0;
}

.brand-wordmark {
  display: block;
  width: 100%;
  height: auto;
}

.header-menu {
  display: flex;
  flex-shrink: 0;
  align-items: center;
  gap: var(--space-sm);
}

.header-actions {
  display: flex;
  align-items: center;
  gap: var(--space-xs);
}

/* Navigation: hidden on phones, where AppBottomNav takes over */
.navigation {
  display: none;
}

/* Each link is a full 44px tap area; the underline sits right below the text */
.nav-link {
  position: relative;
  display: inline-flex;
  align-items: center;
  min-height: var(--tap-min);
  color: var(--color-white);
  font-family: var(--font-body), sans-serif;
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
  text-decoration: none;
}

/* Terracotta underline grows in on hover and marks the active page */
.nav-link::after {
  position: absolute;
  right: 0;
  bottom: var(--space-xs);
  left: 0;
  height: 2px;
  background: var(--color-terracotta);
  content: '';
  transform: scaleX(0);
  transform-origin: left;
  transition: transform var(--duration-normal) var(--ease-out);
}

/* RouterLink sets aria-current="page" on the link of the current page */
.nav-link[aria-current='page']::after {
  transform: scaleX(1);
}

@media (hover: hover) {
  .nav-link:hover {
    color: var(--color-white);
  }

  .nav-link:hover::after {
    transform: scaleX(1);
  }
}

/* Tablet: logo above the navigation and actions, both centred and wrapping */
@media (min-width: 48rem) {
  .header-inner {
    flex-direction: column;
    gap: var(--space-xs);
    padding: var(--space-sm) var(--container-padding) var(--space-xs);
  }

  .brand {
    flex: none;
  }

  .brand-wordmark {
    width: 220px;
  }

  .header-menu {
    flex-wrap: wrap;
    justify-content: center;
    gap: 0 var(--space-md);
  }

  .navigation {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: center;
    gap: 0 var(--space-md);
  }

  .header-actions {
    gap: var(--space-sm);
  }
}

/* Desktop: logo and navigation in one row */
@media (min-width: 64rem) {
  .header-inner {
    flex-direction: row;
    justify-content: space-between;
    gap: var(--space-md);
    padding-bottom: var(--space-sm);
  }

  .brand-wordmark {
    width: 200px;
  }

  .header-menu,
  .navigation {
    flex-wrap: nowrap;
    gap: var(--space-sm);
  }
}
</style>
