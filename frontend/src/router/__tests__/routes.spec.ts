import { describe, expect, it } from 'vitest'
import router from '../index'

describe('router', () => {
  it('registers the styleguide in development (tests run with import.meta.env.DEV = true)', () => {
    expect(import.meta.env.DEV).toBe(true)
    expect(router.hasRoute('styleguide')).toBe(true)
  })
})
