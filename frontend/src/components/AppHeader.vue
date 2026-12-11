<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import logoText from '@/assets/brand/logo-text-light.svg'
import BaseButton from '@/components/base/BaseButton.vue'
import ThemeToggle from '@/components/ThemeToggle.vue'

const { t, locale } = useI18n()

function toggleLanguage() {
  const newLanguage = locale.value === 'de' ? 'en' : 'de'

  locale.value = newLanguage
  localStorage.setItem('language', newLanguage)
}
</script>

<template>
  <header class="header">
    <div class="header-inner">

      <!-- Brand -->
      <!-- Logo: text version, light for the dark header (styleguide logo rules) -->
      <RouterLink to="/" class="brand">
        <img :src="logoText" alt="PRINT&BITE – Startseite" class="brand-wordmark" />
      </RouterLink>

      <!-- Navigation -->
      <nav class="navigation" aria-label="Hauptnavigation">
        <RouterLink to="/" class="nav-link">
          {{ t('navigation.home') }}
        </RouterLink>

        <RouterLink to="/produkte" class="nav-link">
          {{ t('navigation.products') }}
        </RouterLink>

        <RouterLink to="/termine" class="nav-link">
          {{ t('navigation.dates') }}
        </RouterLink>

        <RouterLink to="/archiv" class="nav-link">
          {{ t('navigation.archive') }}
        </RouterLink>

        <RouterLink to="/ueber-uns" class="nav-link">
          {{ t('navigation.about') }}
        </RouterLink>

        <BaseButton variant="secondary" size="sm" to="/kontakt">
          {{ t('navigation.contact') }}
        </BaseButton>

        <!-- Language Switch -->
        <button
          class="language-button tap-target"
          type="button"
          :aria-label="locale === 'de' ? 'Switch to English' : 'Zu Deutsch wechseln'"
          @click="toggleLanguage"
        >
          {{ locale === 'de' ? 'EN' : 'DE' }}
        </button>

        <!-- Light/dark mode (not functional yet) -->
        <ThemeToggle />
      </nav>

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
   Mobile first: logo above a centred, wrapping navigation; one row from 64rem */
.header-inner {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: var(--space-xs);
  max-width: var(--container-width);
  margin: 0 auto;
  padding: var(--space-sm) var(--container-padding) var(--space-xs);
}

.brand {
  flex-shrink: 0;
}

.brand-wordmark {
  display: block;
  width: 180px;
  height: auto;
}

/* Navigation */
.navigation {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: center;
  gap: 0 var(--space-sm);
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

/* Language switch: small outlined pill (tap area via .tap-target) */
.language-button {
  min-height: 36px;
  padding: 0 var(--space-xs);
  border: 2px solid var(--color-white);
  border-radius: var(--radius-pill);
  background: transparent;
  color: var(--color-white);
  font-family: var(--font-body), sans-serif;
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
  letter-spacing: 0.04em;
  cursor: pointer;
  transition:
    background-color var(--duration-normal) var(--ease-out),
    color var(--duration-normal) var(--ease-out);
}

@media (hover: hover) {
  .nav-link:hover {
    color: var(--color-white);
  }

  .nav-link:hover::after {
    transform: scaleX(1);
  }

  .language-button:hover {
    background: var(--color-white);
    color: var(--color-ink);
  }
}

/* Tablet: larger logo, more air between the links */
@media (min-width: 48rem) {
  .brand-wordmark {
    width: 220px;
  }

  .navigation {
    gap: 0 var(--space-md);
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

  .navigation {
    flex-wrap: nowrap;
    gap: var(--space-sm);
  }
}
</style>
