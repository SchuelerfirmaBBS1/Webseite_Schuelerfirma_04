<script setup lang="ts">
/**
 * Consent dialog for external services (only Google Maps so far). Opens on the first visit and again
 * from the cookie icon in the footer. Both choices are equally easy (same button style), as the
 * GDPR requires; closing with × decides nothing and the map stays off.
 * Not shown on the legal pages, so the privacy policy can be read before choosing.
 */
import { computed } from 'vue'
import { useRoute } from 'vue-router'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseModal from '@/components/base/BaseModal.vue'
import { useConsentStore } from '@/stores/consent'

const LEGAL_PATHS = ['/datenschutz', '/impressum']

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
  <BaseModal v-model:open="open" title="Cookies und externe Inhalte" persistent>
    <div class="cookie-consent">
      <p>
        Wir setzen nur Cookies, die für die Webseite technisch nötig sind. Für die Karte zu unserem
        Standort binden wir Google Maps ein. Dabei überträgt dein Browser Daten wie deine IP-Adresse an
        Google, und Google kann Cookies setzen. Die Karte laden wir deshalb nur, wenn du zustimmst.
      </p>
      <p>
        Deine Wahl kannst du jederzeit über das Cookie-Symbol unten auf der Seite ändern. Mehr dazu in
        unserer <RouterLink to="/datenschutz" @click="consent.postpone()">Datenschutzerklärung</RouterLink>.
      </p>
      <p v-if="consent.decided" class="cookie-consent__current">
        Zurzeit: Google Maps {{ consent.googleMaps ? 'erlaubt' : 'nicht erlaubt' }}.
      </p>
    </div>

    <template #actions>
      <!-- Same variant for both on purpose: declining must be as easy and as visible as accepting -->
      <BaseButton variant="secondary" @click="consent.decide(false)">Nur notwendige</BaseButton>
      <BaseButton variant="secondary" @click="consent.decide(true)">Google Maps erlauben</BaseButton>
    </template>
  </BaseModal>
</template>

<style scoped>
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
