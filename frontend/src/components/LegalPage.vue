<script setup lang="ts">
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseSection from '@/components/base/BaseSection.vue'

/**
 * Shared frame of the legal pages (Impressum, Datenschutz): a calm page head and one
 * readable text column. The content comes as plain HTML in the default slot
 * (h2, h3, p, ul, address), styled here so both pages look the same.
 */
defineProps<{
  title: string
  /** Date of the last content check, shown below the title, e.g. "Dezember 2026" */
  updated: string
}>()
</script>

<template>
  <main>
    <BaseSection as="header" tone="cream" spacing="md">
      <BaseHeading eyebrow="Rechtliches" :title="title" :level="1">
        <p>Stand: {{ updated }}</p>
      </BaseHeading>
    </BaseSection>

    <BaseSection tone="light">
      <div class="legal">
        <slot />
      </div>
    </BaseSection>
  </main>
</template>

<style scoped>
/* One text column with a comfortable line length; sections are separated by their h2 */
.legal {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
  max-width: 44rem;
  overflow-wrap: break-word;
}

.legal :slotted(h2) {
  margin-top: var(--space-lg);
  font-size: var(--text-lg);
}

.legal :slotted(h2:first-child) {
  margin-top: 0;
}

.legal :slotted(h3) {
  margin-top: var(--space-xs);
  font-size: var(--text-md);
}

.legal :slotted(ul),
.legal :slotted(ol) {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  margin: 0;
  padding-left: var(--space-md);
}

.legal :slotted(li::marker) {
  color: var(--color-blue);
}

.legal :slotted(address) {
  font-style: normal;
}
</style>
