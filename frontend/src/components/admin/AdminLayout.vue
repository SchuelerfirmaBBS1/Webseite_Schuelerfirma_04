<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { RouterLink, RouterView, useRoute, useRouter } from 'vue-router'
import { ArrowLeft, LayoutDashboard, LogOut, Menu, X } from '@lucide/vue'
import logoText from '@/assets/brand/logo-text-light.svg'
import { useAuthStore } from '@/stores/auth'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import { visibleAreas } from './adminAreas'

/**
 * Frame of the logged-in admin area instead of the public header and footer:
 * dark top bar with account actions, navigation of the areas the user may use
 * (sidebar from 64rem, menu panel below), and the page in the main slot.
 */
const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const areas = computed(() => visibleAreas(auth.can))
// Temporary password: nothing but the change works, so the area navigation is hidden
const restricted = computed(() => auth.mustChangePassword)
const menuOpen = ref(false)

// Height of the sticky top bar, so the sidebar can stick right below it (it changes with
// font size and zoom, so it is measured instead of hard-coded)
const bar = ref<HTMLElement | null>(null)
const barHeight = ref(0)
let barObserver: ResizeObserver | null = null

onMounted(() => {
  if (!bar.value || typeof ResizeObserver === 'undefined') return
  barObserver = new ResizeObserver(([entry]) => {
    barHeight.value = entry?.borderBoxSize?.[0]?.blockSize ?? bar.value?.offsetHeight ?? 0
  })
  barObserver.observe(bar.value)
})

onBeforeUnmount(() => barObserver?.disconnect())
const loggingOut = ref(false)
const logoutError = ref('')

// Close the phone menu after every navigation
watch(
  () => route.fullPath,
  () => {
    menuOpen.value = false
  },
)

async function logout() {
  logoutError.value = ''
  loggingOut.value = true
  try {
    await auth.logout()
    await router.push({ name: 'admin-login' })
  } catch {
    logoutError.value = 'Abmelden zurzeit nicht möglich. Bitte später erneut versuchen.'
  } finally {
    loggingOut.value = false
  }
}
</script>

<template>
  <div
    class="admin-shell"
    :class="{ 'admin-shell--restricted': restricted }"
    :style="{ '--admin-bar-height': `${barHeight}px` }"
  >
    <header ref="bar" class="admin-bar">
      <div class="admin-bar__inner">
        <!-- Logo rules: text version, light on dark, nothing inside the clear space -->
        <RouterLink :to="{ name: 'admin' }" class="admin-bar__brand">
          <img :src="logoText" alt="PRINT&BITE – Übersicht Verwaltung" class="admin-bar__logo" />
        </RouterLink>
        <span class="admin-bar__label">Intern</span>

        <div class="admin-bar__account">
          <BaseButton variant="text" size="sm" href="/">Zur Webseite</BaseButton>
          <span class="admin-bar__user">{{ auth.user?.username }}</span>
          <BaseButton variant="secondary" size="sm" :loading="loggingOut" @click="logout">
            Abmelden
          </BaseButton>
        </div>

        <button
          type="button"
          class="admin-bar__menu-toggle"
          aria-controls="admin-nav"
          :aria-expanded="menuOpen"
          @click="menuOpen = !menuOpen"
        >
          <BaseIcon :icon="menuOpen ? X : Menu" />
          Menü
        </button>
      </div>
    </header>

    <div class="admin-body">
      <nav id="admin-nav" class="admin-nav" :class="{ 'is-open': menuOpen }" aria-label="Verwaltung">
        <ul v-if="!restricted" class="admin-nav__list">
          <li>
            <RouterLink :to="{ name: 'admin' }" class="admin-nav__item">
              <BaseIcon :icon="LayoutDashboard" class="admin-nav__icon" />
              Übersicht
            </RouterLink>
          </li>
          <li v-for="area in areas" :key="area.id">
            <RouterLink v-if="area.to" :to="area.to" class="admin-nav__item">
              <BaseIcon :icon="area.icon" class="admin-nav__icon" />
              {{ area.title }}
            </RouterLink>
            <span v-else class="admin-nav__item admin-nav__item--soon">
              <BaseIcon :icon="area.icon" class="admin-nav__icon" />
              {{ area.title }}
              <span class="admin-nav__soon">bald</span>
            </span>
          </li>
        </ul>

        <!-- Phones: the account actions of the top bar live in the menu -->
        <div class="admin-nav__account">
          <p class="admin-nav__user">Angemeldet als <strong>{{ auth.user?.username }}</strong></p>
          <a href="/" class="admin-nav__item">
            <BaseIcon :icon="ArrowLeft" class="admin-nav__icon" />
            Zur Webseite
          </a>
          <button type="button" class="admin-nav__item" :disabled="loggingOut" @click="logout">
            <BaseIcon :icon="LogOut" class="admin-nav__icon" />
            Abmelden
          </button>
        </div>
      </nav>

      <main class="admin-main">
        <BaseNotice v-if="logoutError" tone="error" class="admin-main__notice">{{ logoutError }}</BaseNotice>
        <RouterView />
      </main>
    </div>
  </div>
</template>

<style scoped>
.admin-shell {
  /* Measured height of the top bar, set inline by the script; 0 until the first measurement */
  --admin-bar-height: 0px;

  display: flex;
  flex-direction: column;
  min-height: 100vh;
  background: var(--color-cream);
}

/* Top bar: same dark surface as the public header, so buttons and shadows switch */
.admin-bar {
  --shadow-color: var(--color-terracotta);
  --color-fg: var(--color-white);
  --color-bg: var(--color-ink);
  --color-line: var(--color-white);
  --color-highlight: var(--color-terracotta);

  position: sticky;
  top: 0;
  z-index: 100;
  background: var(--color-ink);
  color: var(--color-white);
}

.admin-bar__inner {
  display: flex;
  align-items: center;
  gap: var(--space-md);
  padding: var(--space-sm) var(--container-padding);
}

.admin-bar__brand {
  flex-shrink: 0;
}

/* Minimum size of the text logo: 160px wide */
.admin-bar__logo {
  display: block;
  width: 160px;
  height: auto;
}

.admin-bar__label {
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
  text-transform: uppercase;
}

.admin-bar__account {
  display: none;
  align-items: center;
  gap: var(--space-sm);
  margin-left: auto;
}

.admin-bar__user {
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
}

.admin-bar__menu-toggle {
  display: inline-flex;
  align-items: center;
  gap: var(--space-xs);
  min-height: var(--tap-min);
  margin-left: auto;
  padding: 0 var(--space-sm);
  border: var(--border-width) solid var(--color-white);
  border-radius: var(--radius-pill);
  background: transparent;
  color: var(--color-white);
  font-family: var(--font-body), sans-serif;
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
  cursor: pointer;
}

/* Body: navigation panel (phones: only when open) and the page */
.admin-body {
  flex: 1;
}

.admin-nav {
  display: none;
  padding: var(--space-sm) var(--container-padding) var(--space-md);
  background: var(--color-white);
}

.admin-nav.is-open {
  display: block;
}

.admin-nav__list {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  margin: 0;
  padding: 0;
  list-style: none;
}

.admin-nav__item {
  display: flex;
  align-items: center;
  gap: var(--space-xs);
  width: 100%;
  min-height: var(--tap-min);
  padding: 0 var(--space-sm);
  border: none;
  border-radius: var(--radius-sm);
  background: transparent;
  color: var(--color-ink);
  font-family: var(--font-body), sans-serif;
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
  text-align: left;
  text-decoration: none;
  cursor: pointer;
}

.admin-nav__icon {
  flex-shrink: 0;
  color: var(--color-blue);
}

@media (hover: hover) {
  a.admin-nav__item:hover,
  button.admin-nav__item:hover {
    background: var(--color-cream);
  }
}

/* Current page: cream background with a terracotta bar, like the underline of the public nav */
.admin-nav__item[aria-current='page'] {
  background: var(--color-cream);
  box-shadow: inset 4px 0 0 var(--color-terracotta);
}

/* Areas without a page yet: same text colour (contrast), no pointer, "bald" label */
.admin-nav__item--soon {
  cursor: default;
}

.admin-nav__item--soon .admin-nav__icon {
  color: var(--color-grey);
}

.admin-nav__soon {
  margin-left: auto;
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
  text-transform: uppercase;
}

.admin-nav__account {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  margin-top: var(--space-sm);
  padding-top: var(--space-sm);
  border-top: var(--border);
}

.admin-nav__user {
  padding: 0 var(--space-sm);
  font-size: var(--text-sm);
}

.admin-main {
  min-width: 0;
  padding: var(--space-lg) var(--container-padding) var(--space-xl);
}

.admin-main__notice {
  margin-bottom: var(--space-md);
}

/* Desktop: account actions in the top bar, navigation as a fixed sidebar */
@media (min-width: 64rem) {
  .admin-bar__account {
    display: flex;
  }

  .admin-bar__menu-toggle {
    display: none;
  }

  .admin-body {
    display: grid;
    grid-template-columns: 16rem 1fr;
  }

  /* Top bar follows the columns below: logo above the sidebar (16rem), "Intern" starts exactly
     where the sidebar ends */
  .admin-shell:not(.admin-shell--restricted) .admin-bar__inner {
    gap: 0;
    padding-left: 0;
  }

  .admin-shell:not(.admin-shell--restricted) .admin-bar__brand {
    width: 16rem;
    padding-left: var(--container-padding);
  }

  /* The sidebar stays below the sticky top bar while the page scrolls; it scrolls on its
     own if it ever gets taller than the screen */
  .admin-nav,
  .admin-nav.is-open {
    position: sticky;
    top: var(--admin-bar-height);
    display: block;
    align-self: start;
    height: calc(100dvh - var(--admin-bar-height));
    overflow-y: auto;
    padding: var(--space-md) var(--space-sm);
  }

  .admin-nav__account {
    display: none;
  }

  /* No areas to navigate while the password must be changed: page takes the full width */
  .admin-shell--restricted .admin-body {
    grid-template-columns: 1fr;
  }

  .admin-shell--restricted .admin-nav {
    display: none;
  }
}
</style>
