// Client for the public product catalog (/api/public/categories and /api/public/products; #23).
// Anonymous: only visible categories and active products; a hidden price arrives as null.

import { apiFetch } from './http'

/** An image as visitors see it (PublicImageResponse); the list is ordered by the team's sort order. */
export interface PublicImage {
  url: string
  /** Alt text; plain text, never HTML */
  description: string | null
  isPrimary: boolean
}

/** A product as visitors see it (PublicProductResponse). Texts are plain text: render with {{ }}, never v-html. */
export interface PublicProduct {
  id: number
  categoryId: number
  categoryName: string
  name: string
  description: string | null
  /** Euros; null when there is none or the team hid it */
  price: number | null
  images: PublicImage[]
}

export interface PublicCategory {
  id: number
  name: string
}

async function readList<T>(path: string, what: string): Promise<T[]> {
  const response = await apiFetch(path)
  if (!response.ok) {
    throw new Error(`${what} failed with status ${response.status}`)
  }
  return (await response.json()) as T[]
}

/** Visible categories, ordered by name. */
export function listPublicCategories(): Promise<PublicCategory[]> {
  return readList('/api/public/categories', 'Loading the categories')
}

/** Visible products of all categories, ordered by name. */
export function listPublicProducts(): Promise<PublicProduct[]> {
  return readList('/api/public/products', 'Loading the products')
}
