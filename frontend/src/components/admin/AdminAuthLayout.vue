<script setup lang="ts">
import BaseSection from '@/components/base/BaseSection.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'

/**
 * Page frame of the admin entry pages (login, change password): heading with lead text
 * on one side, the form on a white card on the other (stacked on phones).
 */
defineProps<{
  title: string
  /** Second part of the title, on its own line in the highlight colour */
  highlight?: string
}>()
</script>

<template>
  <main>
    <BaseSection tone="cream">
      <div class="admin-auth">
        <BaseHeading eyebrow="Print&Bite · Intern" :title="title" :highlight="highlight" :level="1">
          <slot name="lead" />
        </BaseHeading>

        <div class="admin-auth__card">
          <slot />
        </div>
      </div>
    </BaseSection>
  </main>
</template>

<style scoped>
.admin-auth {
  display: grid;
  gap: var(--space-lg);
  align-items: start;
}

.admin-auth__card {
  width: 100%;
  max-width: 32rem;
  padding: var(--space-md);
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
  box-shadow: var(--shadow-offset) var(--shadow-color);
}

@media (min-width: 48rem) {
  .admin-auth__card {
    padding: var(--space-lg);
  }
}

@media (min-width: 64rem) {
  .admin-auth {
    grid-template-columns: 1fr 1fr;
    gap: var(--space-xl);
  }

  .admin-auth__card {
    justify-self: end;
  }
}
</style>
