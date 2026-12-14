import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { CONSENT_STORAGE_KEY, CONSENT_VERSION, useConsentStore } from '../consent'

function freshStore() {
  setActivePinia(createPinia())
  return useConsentStore()
}

describe('consent store', () => {
  beforeEach(() => {
    localStorage.clear()
    vi.restoreAllMocks()
  })

  it('starts undecided with Google Maps off', () => {
    const consent = freshStore()
    expect(consent.decided).toBe(false)
    expect(consent.googleMaps).toBe(false)
  })

  it('remembers the choice across page loads', () => {
    freshStore().decide(true)
    const stored = JSON.parse(localStorage.getItem(CONSENT_STORAGE_KEY)!)
    expect(stored).toMatchObject({ version: CONSENT_VERSION, googleMaps: true })

    const reloaded = freshStore()
    expect(reloaded.decided).toBe(true)
    expect(reloaded.googleMaps).toBe(true)

    reloaded.decide(false)
    expect(freshStore().googleMaps).toBe(false)
  })

  it('asks again after a version change or with broken data', () => {
    localStorage.setItem(
      CONSENT_STORAGE_KEY,
      JSON.stringify({ version: CONSENT_VERSION - 1, googleMaps: true, decidedAt: '2026-01-01T00:00:00Z' }),
    )
    expect(freshStore().decided).toBe(false)

    localStorage.setItem(CONSENT_STORAGE_KEY, '{not json')
    const consent = freshStore()
    expect(consent.decided).toBe(false)
    expect(consent.googleMaps).toBe(false)
  })

  it('keeps the choice for this page load when storage is blocked', () => {
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new Error('blocked')
    })
    const consent = freshStore()
    consent.decide(true)
    expect(consent.googleMaps).toBe(true)
  })

  it('opens the settings and closes them without a choice', () => {
    const consent = freshStore()
    consent.openSettings()
    expect(consent.settingsOpen).toBe(true)
    consent.postpone()
    expect(consent.settingsOpen).toBe(false)
    expect(consent.postponed).toBe(true)
    expect(consent.decided).toBe(false)
  })
})
