<script setup lang="ts">
import BaseSection from '@/components/base/BaseSection.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'

/**
 * Heading with lead text and the form on a white card. Standalone (login): side by side from
 * 64rem, with its own <main> and cream section. `embedded` (pages inside the admin shell, e.g.
 * change password): always stacked and left-aligned like the dashboard, no own main/section.
 */
withDefaults(
  defineProps<{
    title: string
    /** Second part of the title, on its own line in the highlight colour */
    highlight?: string
    eyebrow?: string
    /** Inside AdminLayout: no own <main> and section */
    embedded?: boolean
  }>(),
  { eyebrow: 'Print&Bite · Intern', embedded: false },
)
</script>

<template>
  <div v-if="embedded" class="admin-auth admin-auth--embedded">
    <BaseHeading :eyebrow="eyebrow" :title="title" :highlight="highlight" :level="1">
      <slot name="lead" />
    </BaseHeading>
    <div class="admin-auth__card">
      <slot />
    </div>
  </div>

  <main v-else>
    <BaseSection tone="cream">
      <div class="admin-auth">
        <BaseHeading :eyebrow="eyebrow" :title="title" :highlight="highlight" :level="1">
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

  /* Inside the admin shell the content area is wide and starts at the sidebar: two columns
     would push the form to the far right edge, so heading and form stay stacked */
  .admin-auth--embedded {
    grid-template-columns: minmax(0, 32rem);
    gap: var(--space-lg);
  }

  .admin-auth--embedded .admin-auth__card {
    justify-self: start;
  }
}
</style>
