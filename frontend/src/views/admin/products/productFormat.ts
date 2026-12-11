import type { AdminProduct } from '@/api/products'

const euro = new Intl.NumberFormat('de-DE', { style: 'currency', currency: 'EUR' })

/** 3.5 -> "3,50 €" */
export function formatPrice(price: number): string {
  return euro.format(price)
}

/**
 * Reads a price typed in German or English notation ("3,50", "3.50", "3,50 €").
 * Empty input -> null (no price); not a number -> NaN, so the form can show an error.
 * Range and decimal places are checked by the backend.
 */
export function parsePrice(input: string): number | null {
  const cleaned = input.replace(/€/g, '').replace(/\s/g, '')
  if (cleaned === '') {
    return null
  }
  // "1.234,50" -> thousands dot dropped, decimal comma -> dot
  const normalised = cleaned.includes(',') ? cleaned.replace(/\./g, '').replace(',', '.') : cleaned
  return /^\d+(\.\d+)?$/.test(normalised) ? Number(normalised) : Number.NaN
}

/** 3.5 -> "3,50" for the input field; null -> "" */
export function priceInputValue(price: number | null): string {
  return price === null ? '' : price.toFixed(2).replace('.', ',')
}

/** What visitors see of the product, as one short status text. */
export function productStatus(product: AdminProduct): string {
  return product.isActive ? 'Sichtbar' : 'Ausgeblendet'
}

/** The image shown on the website slider: the main image, else the first one. */
export function mainImage(product: AdminProduct) {
  return product.images.find((image) => image.isPrimary) ?? product.images[0] ?? null
}
