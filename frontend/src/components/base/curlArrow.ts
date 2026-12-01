/**
 * Geometry of BaseCurlArrow: one line of fixed length plus an arrowhead.
 * `t` runs from 0 (rolled up like a pizza snail, the arrow leaving it at the bottom) to 1
 * (straight arrow). It moves like a tape measure: the snail stays where it is and shrinks,
 * the line is pulled straight out of it to the right, so the arrowhead runs right. Nothing
 * swings around; the coil only gets shorter while the straight part grows.
 *
 * The coil is the innermost part of one fixed spiral (curvature like an Archimedean spiral,
 * 1 / sqrt(distance to the centre), so the loops stay evenly spaced). It is built backwards
 * from the exit point, where the straight part starts and the line points right; the exit
 * point stays fixed.
 */

/** viewBox of the arrow: 44 x 28 units. The rolled-up snail sits above the line, so the whole
 *  arrow is shifted down a little to centre the snail on the text; the straight arrow then sits
 *  slightly below the middle (accepted, user decision) */
export const CURL_ARROW_VIEWBOX = '0 1 44 28'

const LENGTH = 36
/** Straight part at rest, keeps the arrowhead clear of the loops */
const STUB = 0.24 * LENGTH
const SPIRAL = LENGTH - STUB
const STEPS = 160
/** 1.5 turns at rest */
const TURN = 3 * Math.PI
/** Keeps the curvature finite at the very centre of the spiral */
const CENTRE_SOFTNESS = 0.6
/** Fixed exit point: the coil sits to its upper left, the straight line runs right from it */
const EXIT_X = 6
const LINE_Y = 18
const HEAD_SIZE = 5
const HEAD_SPREAD = 0.6

const curvatureShape = (fromCentre: number) => 1 / Math.sqrt(fromCentre + CENTRE_SOFTNESS)

// Scale so the full coil (at rest) turns by TURN
const CURVATURE_SCALE = (() => {
  const step = SPIRAL / STEPS
  let total = 0
  for (let i = 0; i < STEPS; i++) total += curvatureShape((i + 0.5) * step) * step
  return TURN / total
})()

export function curlArrowPath(t: number): string {
  const progress = Math.min(1, Math.max(0, t))
  const coilLength = (1 - progress) * SPIRAL
  const straight = STUB + progress * SPIRAL

  // Walk from the exit point back into the coil (heading left), ending at the centre
  const coil: Array<[number, number]> = [[EXIT_X, LINE_Y]]
  const steps = Math.max(1, Math.round((STEPS * coilLength) / SPIRAL))
  const step = coilLength / steps
  let angle = Math.PI
  for (let i = 0; i < steps && coilLength > 0; i++) {
    const fromCentre = coilLength - (i + 0.5) * step
    angle += CURVATURE_SCALE * curvatureShape(fromCentre) * step
    const [x, y] = coil[coil.length - 1]!
    coil.push([x + step * Math.cos(angle), y + step * Math.sin(angle)])
  }
  coil.reverse() // centre first, exit point last

  const headX = EXIT_X + straight
  const points = [...coil, [headX, LINE_Y] as [number, number]]
  const line = `M ${points.map(([x, y]) => `${x.toFixed(2)} ${y.toFixed(2)}`).join(' L ')}`

  // Arrowhead: the line always points right at the head
  const head = [1, -1]
    .map((side) => {
      const a = Math.PI - side * HEAD_SPREAD
      return `M ${headX.toFixed(2)} ${LINE_Y} L ${(headX + HEAD_SIZE * Math.cos(a)).toFixed(2)} ${(LINE_Y + HEAD_SIZE * Math.sin(a)).toFixed(2)}`
    })
    .join(' ')

  return `${line} ${head}`
}
