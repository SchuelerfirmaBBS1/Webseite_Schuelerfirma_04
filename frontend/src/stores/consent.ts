import { ref } from 'vue'
import { defineStore } from 'pinia'

/**
 * The visitor's choice about external services that need consent (GDPR / TTDSG). Our own cookies
 * (admin session, CSRF token) are technically necessary and need none; the only external service
 * is the Google Maps embed. The choice is kept in localStorage, not in a cookie, and never sent
 * to our backend.
 */
export const CONSENT_STORAGE_KEY = 'printbite.consent'

/** Raise when the services or the text change, so every visitor is asked again. */
export const CONSENT_VERSION = 1

interface StoredConsent {
  version: number
  googleMaps: boolean
  decidedAt: string
}

function readStored(): StoredConsent | null {
  try {
    const value = JSON.parse(localStorage.getItem(CONSENT_STORAGE_KEY) ?? 'null') as unknown
    if (
      value !== null &&
      typeof value === 'object' &&
      (value as StoredConsent).version === CONSENT_VERSION &&
      typeof (value as StoredConsent).googleMaps === 'boolean'
    ) {
      return value as StoredConsent
    }
  } catch {
    // Unreadable or blocked storage: ask again
  }
  return null
}

export const useConsentStore = defineStore('consent', () => {
  const stored = readStored()

  /** Whether the visitor has chosen (in this version) */
  const decided = ref(stored !== null)
  /** Whether the Google Maps embed may load */
  const googleMaps = ref(stored?.googleMaps ?? false)
  /** The settings were opened on purpose (cookie icon in the footer) */
  const settingsOpen = ref(false)
  /** Closed with × without choosing; asked again on the next visit */
  const postponed = ref(false)

  function decide(allowGoogleMaps: boolean) {
    googleMaps.value = allowGoogleMaps
    decided.value = true
    settingsOpen.value = false
    const record: StoredConsent = {
      version: CONSENT_VERSION,
      googleMaps: allowGoogleMaps,
      decidedAt: new Date().toISOString(),
    }
    try {
      localStorage.setItem(CONSENT_STORAGE_KEY, JSON.stringify(record))
    } catch {
      // Storage blocked (e.g. private mode settings): the choice holds until the page is reloaded
    }
  }

  function openSettings() {
    settingsOpen.value = true
  }

  /** Closes the dialog without a choice */
  function postpone() {
    settingsOpen.value = false
    postponed.value = true
  }

  return { decided, googleMaps, settingsOpen, postponed, decide, openSettings, postpone }
})
