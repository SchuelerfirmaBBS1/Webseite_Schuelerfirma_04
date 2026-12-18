<script setup lang="ts">
import { onMounted, ref, useId, watch } from 'vue'
import { X, type LucideIcon } from '@lucide/vue'
import BaseIcon from './BaseIcon.vue'

/**
 * Modal dialog on top of the native <dialog>: the browser keeps focus inside,
 * Esc closes it, and the page behind becomes inert.
 * Open and close it with v-model:open.
 */
const props = withDefaults(
  defineProps<{
    title: string
    /** Small label above the title */
    eyebrow?: string
    /** Optional large Lucide icon (48px, ink) before the title; decorative. Slot `icon` replaces it */
    icon?: LucideIcon
    /**
     * sm 26rem (short confirmations), md 36rem (default), lg 44rem (forms with several actions),
     * full: the whole screen on a cream page surface, content in the page container (for
     * something page-sized like the quiz, opened in place without leaving the page)
     */
    size?: 'sm' | 'md' | 'lg' | 'full'
    /**
     * Only the × button (or an action) closes it, not Esc or a click on the backdrop.
     * For content that must not get lost by accident, e.g. a password shown only once
     */
    persistent?: boolean
  }>(),
  { size: 'md', persistent: false },
)

const open = defineModel<boolean>('open', { default: false })

const dialog = ref<HTMLDialogElement | null>(null)
const titleId = useId()

function sync(isOpen: boolean) {
  const el = dialog.value
  if (!el) return
  if (isOpen && !el.open) el.showModal()
  if (!isOpen && el.open) el.close()
}

watch(open, sync)
onMounted(() => sync(open.value))

/** Native close (Esc key or dialog.close()) */
function onClose() {
  open.value = false
}

/** A click on the dialog element itself (not its content) is a click on the backdrop */
function onClick(event: MouseEvent) {
  if (event.target === dialog.value && !props.persistent) open.value = false
}

/** Esc fires `cancel` before `close`; a persistent modal stays open */
function onCancel(event: Event) {
  if (props.persistent) event.preventDefault()
}
</script>

<template>
  <dialog
    ref="dialog"
    class="base-modal"
    :class="{ 'base-modal--sm': size === 'sm', 'base-modal--lg': size === 'lg', 'base-modal--full': size === 'full' }"
    :aria-labelledby="titleId"
    @close="onClose"
    @cancel="onCancel"
    @click="onClick"
  >
    <div class="base-modal__panel">
      <header class="base-modal__header">
        <div class="base-modal__heading">
          <slot name="icon">
            <BaseIcon v-if="icon" :icon="icon" size="xl" class="base-modal__icon" />
          </slot>
          <div>
            <p v-if="eyebrow" class="base-modal__eyebrow">{{ eyebrow }}</p>
            <h2 :id="titleId" class="base-modal__title">{{ title }}</h2>
          </div>
        </div>
        <button type="button" class="base-modal__close tap-target" aria-label="Schließen" @click="open = false">
          <BaseIcon :icon="X" />
        </button>
      </header>

      <div class="base-modal__body">
        <slot />
      </div>

      <footer v-if="$slots.actions" class="base-modal__actions">
        <slot name="actions" />
      </footer>
    </div>
  </dialog>
</template>

<style scoped>
.base-modal {
  width: min(100% - 2 * var(--space-sm), 36rem);
  max-height: min(90vh, 48rem);
  padding: 0;
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
  color: var(--color-ink);
  box-shadow: var(--shadow-offset) var(--shadow-color);
}

.base-modal--sm {
  width: min(100% - 2 * var(--space-sm), 26rem);
}

.base-modal--lg {
  width: min(100% - 2 * var(--space-sm), 44rem);
}

/* Full screen: no card look, the dialog is the page; content keeps the page container width */
.base-modal--full {
  width: 100%;
  max-width: none;
  height: 100%;
  max-height: none;
  margin: 0;
  border: 0;
  border-radius: 0;
  background: var(--color-cream);
  box-shadow: none;
}

.base-modal--full .base-modal__panel {
  width: 100%;
  max-width: var(--container-width);
  margin-inline: auto;
  padding: var(--space-lg) var(--container-padding);
}

.base-modal::backdrop {
  background: color-mix(in srgb, var(--color-ink) 55%, transparent);
}

.base-modal[open] {
  animation: base-modal-in var(--duration-normal) var(--ease-out);
}

.base-modal__panel {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
  padding: var(--space-lg);
}

.base-modal__header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: var(--space-sm);
}

.base-modal__heading {
  display: flex;
  align-items: center;
  gap: var(--space-sm);
}

.base-modal__icon {
  color: var(--color-ink);
}

.base-modal__eyebrow {
  margin-bottom: var(--space-xs);
  color: var(--color-ink);
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
  text-transform: uppercase;
}

.base-modal__title {
  font-size: var(--text-xl);
}

.base-modal__close {
  flex-shrink: 0;
  display: grid;
  place-items: center;
  width: 2.5rem;
  height: 2.5rem;
  border: var(--border);
  border-radius: 50%;
  background: transparent;
  cursor: pointer;
  transition: background-color var(--duration-fast) var(--ease-out);
}

@media (hover: hover) {
  .base-modal__close:hover {
    background: var(--color-cream);
  }
}

.base-modal__body {
  color: var(--color-ink);
}

.base-modal__actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: var(--space-sm);
}

@keyframes base-modal-in {
  from {
    opacity: 0;
    transform: translateY(12px) scale(0.98);
  }
}
</style>
