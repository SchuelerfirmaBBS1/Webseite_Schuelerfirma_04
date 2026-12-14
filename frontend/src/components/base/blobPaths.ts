/**
 * The two organic blob outlines of the design system, shared by BaseBlob (decorative shape)
 * and BaseImage frame="blob" (photo clipped to the same outline), so both always match.
 * Drawn in a 460 x 460 box; the shape itself spans roughly x 30-430 and y 35-435.
 */
export const blobPaths = {
  1: 'M421 287c-20 92-118 152-214 135C111 405 31 330 41 233 52 135 112 49 214 41c101-8 228 54 207 246Z',
  2: 'M407 168c35 82 4 196-82 236-87 40-210 12-262-68-51-80-26-190 49-252 76-61 260-1 295 84Z',
} as const

export type BlobShape = keyof typeof blobPaths

/**
 * Maps the drawn outline onto a 1 x 1 box (SVG objectBoundingBox units), so a photo of any
 * size can be clipped with it: move the shape's top left corner to 0 and scale 400 units to 1.
 */
export const blobUnitTransform = 'scale(0.0025) translate(-30 -35)'
