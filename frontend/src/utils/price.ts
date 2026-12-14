const euro = new Intl.NumberFormat('de-DE', { style: 'currency', currency: 'EUR' })

/** 3.5 -> "3,50 €" (public product page and admin) */
export function formatPrice(price: number): string {
  return euro.format(price)
}
