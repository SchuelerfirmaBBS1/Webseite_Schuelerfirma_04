<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import { CURL_ARROW_VIEWBOX, curlArrowPath } from './curlArrow'

/**
 * Our own animated arrow: rolled up like a pizza snail at rest, it stretches into a straight
 * arrow like a tape measure (the snail stays put and shrinks, the arrowhead runs right).
 * Deliberate exception to "only Lucide icons": it is the one custom, animated arrow.
 * Used through BaseButton `curl`, sparingly: only on a link that stands alone; never in header
 * or footer, never on cards or image sliders (a curl alone does not read as "continue").
 *
 * Trigger: on devices with hover it stretches out while the surrounding link/button is hovered
 * or focused and rolls back up afterwards; on touch devices it stretches out once when it
 * scrolls into view. With reduced motion it jumps instead of animating.
 */

const DURATION_MS = 420

const root = ref<SVGSVGElement | null>(null)
/** 0 = rolled up, 1 = straight */
const progress = ref(0)
const d = computed(() => curlArrowPath(progress.value))

let frame = 0
let host: Element | null = null
let observer: IntersectionObserver | null = null

function prefersReducedMotion() {
  return window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false
}

function animateTo(target: number) {
  cancelAnimationFrame(frame)
  if (prefersReducedMotion()) {
    progress.value = target
    return
  }
  const from = progress.value
  const start = performance.now()
  const duration = DURATION_MS * Math.abs(target - from)
  const tick = (now: number) => {
    const linear = duration === 0 ? 1 : Math.min(1, (now - start) / duration)
    const eased = 1 - (1 - linear) ** 3 // ease-out
    progress.value = from + (target - from) * eased
    if (linear < 1) frame = requestAnimationFrame(tick)
  }
  frame = requestAnimationFrame(tick)
}

const unroll = () => animateTo(1)
const rollUp = () => animateTo(0)

onMounted(() => {
  const el = root.value
  if (!el) return
  const canHover = window.matchMedia?.('(hover: hover)').matches ?? true

  if (canHover) {
    host = el.closest('a, button') ?? el.parentElement
    host?.addEventListener('mouseenter', unroll)
    host?.addEventListener('mouseleave', rollUp)
    host?.addEventListener('focusin', unroll)
    host?.addEventListener('focusout', rollUp)
  } else if ('IntersectionObserver' in window) {
    observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) {
          unroll()
          observer?.disconnect()
        }
      },
      { threshold: 1 },
    )
    observer.observe(el)
  } else {
    progress.value = 1
  }
})

onBeforeUnmount(() => {
  cancelAnimationFrame(frame)
  host?.removeEventListener('mouseenter', unroll)
  host?.removeEventListener('mouseleave', rollUp)
  host?.removeEventListener('focusin', unroll)
  host?.removeEventListener('focusout', rollUp)
  observer?.disconnect()
})
</script>

<template>
  <svg
    ref="root"
    class="base-curl-arrow"
    :viewBox="CURL_ARROW_VIEWBOX"
    aria-hidden="true"
    focusable="false"
  >
    <path :d="d" class="base-curl-arrow__line" />
  </svg>
</template>

<style scoped>
/* Big enough that the rolled-up spiral reads as a pizza snail; wide enough for the straight arrow */
.base-curl-arrow {
  flex-shrink: 0;
  width: 3.15em; /* 44 x 28 viewBox at 2em height */
  height: 2em;
  overflow: visible;
  vertical-align: middle;
}

/* Same 2px line with round ends as BaseIcon, in the text colour */
.base-curl-arrow__line {
  fill: none;
  stroke: currentColor;
  stroke-width: 2px;
  stroke-linecap: round;
  stroke-linejoin: round;
  vector-effect: non-scaling-stroke;
}
</style>
