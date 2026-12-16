// Shared client for the images of products and events (/api/admin/products/{id}/images,
// /api/admin/events/{id}/images). Both owners use the same request and response shapes; only the
// base path differs. 401/403 throw SessionExpiredError/ForbiddenError (handled by useAdminErrors).

import { apiFetch } from './http'
import { mutation, type MutationResult } from './results'

/** Image.cs: limit of the description */
export const IMAGE_DESCRIPTION_MAX = 500
/** Images:MaxFilesPerRequest (default) */
export const MAX_FILES_PER_UPLOAD = 10
/** Images are stored without their original; the backend accepts only these (recognised by content) */
export const IMAGE_TYPES = 'image/jpeg,image/png,image/webp'

/** Uploads of several phone photos take longer than the normal request limit. */
const UPLOAD_TIMEOUT_MS = 120_000

/** An image as the admin area sees it (ImageResponse). */
export interface AdminImage {
  imageId: number
  fileName: string
  /** Shown as caption/alt text on the website; plain text */
  description: string | null
  contentType: string
  /** Size in bytes */
  length: number
  /** Lower values come first */
  sortOrder: number
  /** Main image: the one the website shows first */
  isPrimary: boolean
  /** File URL */
  url: string
}

export interface UpdateImageRequest {
  description: string | null
  sortOrder: number
  isPrimary: boolean
}

export type UploadResult = MutationResult<AdminImage[]> | { ok: false; reason: 'too-large' }

/**
 * The image endpoints of one owner, so the images editor works for products and events alike.
 * Each function talks to `<basePath>` or `<basePath>/{imageId}`.
 */
export interface ImagesApi {
  /** Appended after the existing ones; the first image of an owner becomes its main image. */
  upload(files: File[]): Promise<UploadResult>
  /** A new main image takes the flag from the old one. */
  update(imageId: number, request: UpdateImageRequest): Promise<MutationResult<AdminImage>>
  remove(imageId: number): Promise<MutationResult<void>>
}

/** The image endpoints below `basePath`, e.g. `/api/admin/events/3/images`. */
export function imagesApi(basePath: string): ImagesApi {
  return {
    async upload(files) {
      const form = new FormData()
      for (const file of files) {
        form.append('files', file)
      }
      const response = await apiFetch(basePath, { method: 'POST', form, timeoutMs: UPLOAD_TIMEOUT_MS })
      // 413: the request or a file is too large
      if (response.status === 413) {
        return { ok: false, reason: 'too-large' }
      }
      return mutation(response, 'Uploading the images')
    },
    async update(imageId, request) {
      const response = await apiFetch(`${basePath}/${imageId}`, { method: 'PUT', json: request })
      return mutation(response, 'Updating the image')
    },
    async remove(imageId) {
      const response = await apiFetch(`${basePath}/${imageId}`, { method: 'DELETE' })
      return mutation(response, 'Deleting the image')
    },
  }
}
