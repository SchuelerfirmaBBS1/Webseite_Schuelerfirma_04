import { describe, expect, it } from 'vitest'
import { formatPrice, parsePrice, priceInputValue } from '../productFormat'

describe('productFormat', () => {
  it.each([
    ['3,50', 3.5],
    ['3.50', 3.5],
    [' 12 € ', 12],
    ['1.234,5', 1234.5],
    ['', null],
    ['   ', null],
  ])('reads the price %j', (input, expected) => {
    expect(parsePrice(input)).toBe(expected)
  })

  it.each(['abc', '3,5,0', '-2', '3,'])('rejects %j as not a number', (input) => {
    expect(parsePrice(input)).toBeNaN()
  })

  it('formats prices the German way', () => {
    expect(formatPrice(3.5).replace(/\s/g, ' ')).toBe('3,50 €')
    expect(priceInputValue(3.5)).toBe('3,50')
    expect(priceInputValue(null)).toBe('')
  })
})
