
<script setup lang="ts">
import { onMounted, onUnmounted, ref } from 'vue'

const animationStage = ref<HTMLElement | null>(null)
const isVisible = ref(false)

let observer: IntersectionObserver | null = null

onMounted(() => {
  if (!animationStage.value) return

  observer = new IntersectionObserver(
    ([entry]) => {
      if (entry?.isIntersecting) {
        isVisible.value = true
        observer?.disconnect()
      }
    },
    {
      threshold: 0.35,
    },
  )

  observer.observe(animationStage.value)
})

onUnmounted(() => {
  observer?.disconnect()
})
</script>

<template>
  <div
    ref="animationStage"
    class="print-animation"
    :class="{ 'is-visible': isVisible }"
    aria-label="Ein kleiner 3D-Drucker stellt einen Anhänger her"
  >
    <div class="animation-heading">
      <span>FROM IDEA TO OBJECT</span>
      <span>3D PRINTING · HA26B</span>
    </div>

    <svg
      class="printer-illustration"
      viewBox="0 0 320 180"
      role="img"
      aria-hidden="true"
    >
      <!-- Printer frame -->
      <path
        class="printer-frame"
        d="M75 145 V35 H245 V145"
      />

      <!-- Top bar -->
      <path
        class="printer-detail"
        d="M75 35 H245"
      />

      <!-- Print head rail -->
      <path
        class="printer-detail"
        d="M105 55 H215"
      />

      <!-- Moving print head -->
      <g class="print-head">
        <rect x="145" y="45" width="30" height="22" rx="4" />
        <path d="M150 67 L170 67 L165 78 L155 78 Z" />
        <path class="nozzle" d="M160 78 V92" />
      </g>

      <!-- Print bed -->
      <path
        class="printer-detail"
        d="M95 145 H225"
      />

      <!-- Printed keychain -->
      <g class="printed-object">
        <path
          class="keychain-outline"
          d="M145 130
             C145 117 155 107 168 107
             C181 107 191 117 191 130
             C191 143 181 153 168 153
             C155 153 145 143 145 130 Z"
        />

        <circle
          class="keychain-hole"
          cx="168"
          cy="117"
          r="4"
        />

        <path
          class="keychain-detail"
          d="M168 125
             L171 132
             L178 133
             L173 138
             L174 145
             L168 141
             L162 145
             L163 138
             L158 133
             L165 132 Z"
        />
      </g>

      <!-- Small decorative details -->
      <circle class="printer-screw" cx="85" cy="45" r="3" />
      <circle class="printer-screw" cx="235" cy="45" r="3" />
      <path class="printer-base" d="M60 155 H260" />
    </svg>

    <div class="animation-caption">
      <span class="caption-dot"></span>
      <span>Layer by layer.</span>
      <span class="caption-finish">Made with ideas.</span>
    </div>
  </div>
</template>

<style scoped>
.print-animation {
  position: relative;
  overflow: hidden;
  padding: 1.5rem;
  background: #f5f4ef;
  color: #1e222c;
}

.animation-heading {
  display: flex;
  justify-content: space-between;
  gap: 1rem;
  color: #68717c;
  font-size: 0.55rem;
  font-weight: 800;
  letter-spacing: 0.12em;
}

.printer-illustration {
  display: block;
  width: 100%;
  max-width: 320px;
  height: auto;
  margin: 0.8rem auto 0;
}

.printer-frame {
  fill: none;
  stroke: #4d648a;
  stroke-width: 7;
  stroke-linecap: round;
  stroke-linejoin: round;
}

.printer-detail {
  fill: none;
  stroke: #8b949b;
  stroke-width: 4;
  stroke-linecap: round;
}

.print-head {
  fill: #d9a477;
  transform: translateX(-35px);
}

.is-visible .print-head {
  animation: print-movement 2.4s ease-in-out forwards;
}

.nozzle {
  fill: none;
  stroke: #b98559;
  stroke-width: 3;
  stroke-linecap: round;
}

.printed-object {
  opacity: 0;
  transform: scaleY(0.05);
  transform-origin: 168px 153px;
}

.is-visible .printed-object {
  animation: object-creation 2s ease-out 0.4s forwards;
}

.keychain-outline {
  fill: #d9a477;
  stroke: #b98559;
  stroke-width: 2;
}

.keychain-hole {
  fill: #f5f4ef;
}

.keychain-detail {
  fill: #4d648a;
}

.printer-screw {
  fill: #d9a477;
}

.printer-base {
  fill: none;
  stroke: #1e222c;
  stroke-width: 5;
  stroke-linecap: round;
}

.animation-caption {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  color: #68717c;
  font-size: 0.7rem;
}

.caption-dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: #d9a477;
}

.caption-finish {
  margin-left: auto;
  color: #4d648a;
  font-weight: 800;
}

@keyframes print-movement {
  0% {
    transform: translateX(-35px);
  }

  25% {
    transform: translateX(0);
  }

  50% {
    transform: translateX(35px);
  }

  75% {
    transform: translateX(0);
  }

  100% {
    transform: translateX(0);
  }
}

@keyframes object-creation {
  from {
    opacity: 0;
    transform: scaleY(0.05);
  }

  to {
    opacity: 1;
    transform: scaleY(1);
  }
}

@media (max-width: 600px) {
  .print-animation {
    padding: 1.2rem;
  }

  .animation-heading {
    font-size: 0.48rem;
  }
}

@media (prefers-reduced-motion: reduce) {
  .is-visible .print-head,
  .is-visible .printed-object {
    animation: none;
    opacity: 1;
    transform: none;
  }
}
</style>
