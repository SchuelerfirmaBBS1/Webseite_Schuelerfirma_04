<script setup lang="ts">
import { CircleAlert, Info } from '@lucide/vue'
import BaseIcon from './BaseIcon.vue'

/**
 * Message for a whole form or page, e.g. "Passwort geändert" or "Anmeldung zurzeit nicht möglich".
 * Messages for a single field belong in BaseField `error` instead.
 */
withDefaults(
  defineProps<{
    /** info: neutral or success note (announced politely); error: something failed (announced at once) */
    tone?: 'info' | 'error'
  }>(),
  { tone: 'info' },
)
</script>

<template>
  <div
    class="base-notice"
    :class="{ 'base-notice--error': tone === 'error' }"
    :role="tone === 'error' ? 'alert' : 'status'"
  >
    <BaseIcon :icon="tone === 'error' ? CircleAlert : Info" class="base-notice__icon" />
    <div class="base-notice__text">
      <slot />
    </div>
  </div>
</template>

<style scoped>
.base-notice {
  display: flex;
  align-items: flex-start;
  gap: var(--space-xs);
  padding: var(--space-xs) var(--space-sm);
  border: var(--border);
  border-radius: var(--radius-sm);
  background: var(--color-cream);
  color: var(--color-ink);
  font-size: var(--text-sm);
}

.base-notice--error {
  border-color: var(--color-error);
}

/* Icon carries the tone colour; the text stays ink for contrast */
.base-notice__icon {
  flex-shrink: 0;
  margin-top: 0.15em;
  color: var(--color-blue);
}

.base-notice--error .base-notice__icon {
  color: var(--color-error);
}
</style>
