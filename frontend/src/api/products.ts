// Client for the product management of the backend (/api/admin/products, /api/admin/categories and
// /api/admin/products/{id}/images; AdminProductsController, AdminCategoriesController, AdminProductImagesController).
// Reading needs products.read, changing products.manage; the price switch alone needs
// products.toggle-price-visibility. 401/403 throw SessionExpiredError/ForbiddenError (handled by useAdminErrors).

import { apiFetch } from './http'
import { mutation, readJson, type MutationResult } from './results'

/** Limits of the backend (Domain/Product.cs, Category.cs, Image.cs), mirrored for maxlength hints. */
export const PRODUCT_NAME_MAX = 200
/** Our own limit, so the text fits a product card; the backend allows 4000 */
export const PRODUCT_DESCRIPTION_MAX = 140
export const CATEGORY_NAME_MAX = 100
export const IMAGE_DESCRIPTION_MAX = 500
/** Images:MaxFilesPerRequest (default) */
export const MAX_FILES_PER_UPLOAD = 10
/** Images are stored without their original; the backend accepts only these (recognised by content) */
export const IMAGE_TYPES = 'image/jpeg,image/png,image/webp'

/** Uploads of several phone photos take longer than the normal request limit. */
const UPLOAD_TIMEOUT_MS = 120_000

/** An image of a product as the admin area sees it (ImageResponse). */
export interface ProductImage {
  imageId: number
  fileName: string
  /** Shown as caption/alt text on the website; plain text */
  description: string | null
  contentType: string
  /** Size in bytes */
  length: number
  /** Lower values come first */
  sortOrder: number
  /** Main image: the one shown on the website's slider */
  isPrimary: boolean
  /** Admin file URL, works with the session cookie */
  url: string
}

/** A product with all internal fields (ProductResponse). */
export interface AdminProduct {
  productId: number
  categoryId: number
  categoryName: string
  name: string
  description: string | null
  /** Price in euros; shown on the website only if isPriceVisible */
  price: number | null
  isPriceVisible: boolean
  /** Inactive products are hidden on the website */
  isActive: boolean
  /** Ordered by sortOrder */
  images: ProductImage[]
}

export interface AdminCategory {
  categoryId: number
  name: string
  /** A hidden category hides all of its products on the website */
  isVisible: boolean
}

export interface SaveProductRequest {
  categoryId: number
  name: string
  description: string | null
  price: number | null
  isPriceVisible: boolean
  isActive: boolean
}

export interface SaveCategoryRequest {
  name: string
  isVisible: boolean
}

export interface UpdateImageRequest {
  description: string | null
  sortOrder: number
  isPrimary: boolean
}

/** All categories, ordered by name. */
export async function listCategories(): Promise<AdminCategory[]> {
  return readJson(await apiFetch('/api/admin/categories'), 'Loading the categories')
}

/** All products (also inactive ones), ordered by name. */
export async function listProducts(): Promise<AdminProduct[]> {
  return readJson(await apiFetch('/api/admin/products'), 'Loading the products')
}

export async function createCategory(request: SaveCategoryRequest): Promise<MutationResult<AdminCategory>> {
  const response = await apiFetch('/api/admin/categories', { method: 'POST', json: request })
  return mutation(response, 'Creating the category')
}

/** Renames a category and shows or hides it (with its products). 409: name taken. */
export async function updateCategory(
  categoryId: number,
  request: SaveCategoryRequest,
): Promise<MutationResult<AdminCategory>> {
  const response = await apiFetch(`/api/admin/categories/${categoryId}`, { method: 'PUT', json: request })
  return mutation(response, 'Updating the category')
}

/** Deletes an empty category. 409: it still contains products. */
export async function deleteCategory(categoryId: number): Promise<MutationResult<void>> {
  const response = await apiFetch(`/api/admin/categories/${categoryId}`, { method: 'DELETE' })
  return mutation(response, 'Deleting the category')
}

export async function createProduct(request: SaveProductRequest): Promise<MutationResult<AdminProduct>> {
  const response = await apiFetch('/api/admin/products', { method: 'POST', json: request })
  return mutation(response, 'Creating the product')
}

/** Replaces all fields of a product; its images stay as they are. */
export async function updateProduct(
  productId: number,
  request: SaveProductRequest,
): Promise<MutationResult<AdminProduct>> {
  const response = await apiFetch(`/api/admin/products/${productId}`, { method: 'PUT', json: request })
  return mutation(response, 'Updating the product')
}

/** Shows or hides the price on the website; the only product change the role User may make. */
export async function setPriceVisibility(productId: number, isPriceVisible: boolean): Promise<MutationResult<void>> {
  const response = await apiFetch(`/api/admin/products/${productId}/price-visibility`, {
    method: 'PUT',
    json: { isPriceVisible },
  })
  return mutation(response, 'Changing the price visibility')
}

/** Deletes a product together with its images. */
export async function deleteProduct(productId: number): Promise<MutationResult<void>> {
  const response = await apiFetch(`/api/admin/products/${productId}`, { method: 'DELETE' })
  return mutation(response, 'Deleting the product')
}

/**
 * Uploads images (appended after the existing ones; the first image of a product becomes its main image).
 * 400: unsupported file (message at `files`); 413: too large.
 */
export async function uploadImages(
  productId: number,
  files: File[],
): Promise<MutationResult<ProductImage[]> | { ok: false; reason: 'too-large' }> {
  const form = new FormData()
  for (const file of files) {
    form.append('files', file)
  }
  const response = await apiFetch(`/api/admin/products/${productId}/images`, {
    method: 'POST',
    form,
    timeoutMs: UPLOAD_TIMEOUT_MS,
  })
  if (response.status === 413) {
    return { ok: false, reason: 'too-large' }
  }
  return mutation(response, 'Uploading the images')
}

/** Changes description, position and main-image flag; a new main image takes the flag from the old one. */
export async function updateImage(
  productId: number,
  imageId: number,
  request: UpdateImageRequest,
): Promise<MutationResult<ProductImage>> {
  const response = await apiFetch(`/api/admin/products/${productId}/images/${imageId}`, {
    method: 'PUT',
    json: request,
  })
  return mutation(response, 'Updating the image')
}

export async function deleteImage(productId: number, imageId: number): Promise<MutationResult<void>> {
  const response = await apiFetch(`/api/admin/products/${productId}/images/${imageId}`, { method: 'DELETE' })
  return mutation(response, 'Deleting the image')
}
