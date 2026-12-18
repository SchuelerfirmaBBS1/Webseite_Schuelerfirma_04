<script setup lang="ts">
/**
 * Consent dialog for external services (only Google Maps so far). Opens on the first visit and again
 * from the cookie icon in the footer. Both choices are equally easy (same button style), as the
 * GDPR requires; closing with × decides nothing and the map stays off.
 * Not shown on the legal pages, so the privacy policy can be read before choosing.
 */
import { computed } from 'vue'
import { useRoute } from 'vue-router'
import { Cookie } from '@lucide/vue'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseDecor from '@/components/base/BaseDecor.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseModal from '@/components/base/BaseModal.vue'
import { useConsentStore } from '@/stores/consent'

const LEGAL_PATHS = ['/datenschutz', '/impressum']

interface Crumb {
  kind: 'salt' | 'grain'
  size: 'sm' | 'md'
  style: Record<string, string>
}

/**
 * Crumbs keep the same room to the dialog edge and to the buttons at every width, because every
 * distance is built from the padding (--space-lg): half the padding (EDGE) puts a grain right in the
 * middle between edge and button.
 */
const EDGE = 'var(--space-lg) / 2'

/** A single grain (sm box 1.5rem), placed by its centre against a lower corner of the dialog */
function grain(side: 'left' | 'right', x: string, y: string, scale: number, turn: number): Crumb {
  return {
    kind: 'grain',
    size: 'sm',
    style: {
      [side]: `calc(${x} - 0.75rem)`,
      bottom: `calc(${y} - 0.75rem)`,
      transform: `scale(${scale}) rotate(${turn}deg)`,
    },
  }
}

/**
 * The salt cluster as on /styleguide (md, unscaled: scaling a smaller one would also scale its 3px
 * outlines and close the gaps between the grains). Its grains start 0.45rem from the box's left and end
 * 0.55rem above its bottom, so the cluster itself starts on the text's left edge (--space-lg). The left
 * side sits 0.5rem (8px) higher than the grains on the right.
 */
const cluster: Crumb = {
  kind: 'salt',
  size: 'md',
  style: { left: 'calc(var(--space-lg) - 0.45rem)', bottom: `calc(${EDGE} - 0.05rem)` },
}

/** Left: the cluster and one grain before "Nur notwendige"; right: three grains in the padding beside
 *  and below "Google Maps erlauben" */
const crumbs: Crumb[] = [
  cluster,
  grain('left', 'var(--space-lg) + 4rem', `${EDGE} + 0.5rem`, 0.6, -15),
  grain('right', EDGE, 'var(--space-lg) + 2.4rem', 0.5, 20),
  grain('right', EDGE, 'var(--space-lg) + 0.9rem', 0.6, -40),
  grain('right', `${EDGE} + 1.4rem`, EDGE, 0.6, 30),
]

const consent = useConsentStore()
const route = useRoute()

const open = computed({
  get: () =>
    consent.settingsOpen ||
    (!consent.decided && !consent.postponed && !LEGAL_PATHS.includes(route.path)),
  set: (value: boolean) => {
    if (!value) consent.postpone()
  },
})
</script>

<template>
  <BaseModal v-model:open="open" title="Cookies und externe Inhalte." size="lg" persistent>
    <template #icon>
      <BaseIcon :icon="Cookie" size="xl" class="cookie-consent__icon" />
    </template>

    <div class="cookie-consent">
      <p>
        Wir verwenden nur Cookies, die für den Betrieb dieser Website technisch notwendig sind. Für die
        Karte mit unserem Standort nutzen wir Google Maps. Dabei überträgt dein Browser Daten wie deine
        IP-Adresse an Google, außerdem kann Google Cookies setzen. Deshalb laden wir die Karte nur mit
        deiner Zustimmung.
      </p>
      <p>
        Deine Auswahl kannst du jederzeit über das Cookie-Symbol unten auf der Seite ändern. Mehr dazu
        erfährst du in unserer
        <RouterLink to="/datenschutz" @click="consent.postpone()">Datenschutzerklärung</RouterLink>.
      </p>
      <p v-if="consent.decided" class="cookie-consent__current">
        Aktuelle Auswahl: Google Maps ist {{ consent.googleMaps ? 'erlaubt' : 'nicht erlaubt' }}.
      </p>
    </div>

    <template #actions>
      <!-- Same variant for both on purpose: declining must be as easy and as visible as accepting -->
      <BaseButton variant="secondary" @click="consent.decide(false)">Nur notwendige Cookies</BaseButton>
      <BaseButton variant="secondary" @click="consent.decide(true)">Google Maps erlauben</BaseButton>

      <!-- Crumbs from 48rem, where the lg dialog leaves room beside the buttons -->
      <BaseDecor
        v-for="(item, index) in crumbs"
        :key="index"
        :kind="item.kind"
        :size="item.size"
        class="cookie-consent__crumb"
        :style="item.style"
      />
    </template>
  </BaseModal>
</template>

<style scoped>
.cookie-consent__icon {
  color: var(--color-terracotta);
}

/* Crumbs: terracotta salt clusters and grains, placed against the dialog (the nearest positioned
   box); positions in `crumbs`. Only from 48rem: from there the dialog has its full lg width (44rem),
   which leaves room left of the buttons for the cluster; below, the buttons fill the width */
.cookie-consent__crumb {
  position: absolute;
  display: none;
}

@media (min-width: 48rem) {
  .cookie-consent__crumb {
    display: block;
  }
}

.cookie-consent {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
}

.cookie-consent a {
  color: var(--color-blue);
  text-decoration: underline;
}

.cookie-consent__current {
  font-weight: var(--weight-bold);
}
</style>
