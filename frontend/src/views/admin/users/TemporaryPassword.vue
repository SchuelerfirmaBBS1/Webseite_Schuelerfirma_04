<script setup lang="ts">
import { ref } from 'vue'
import { Copy } from '@lucide/vue'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseField from '@/components/base/BaseField.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseInput from '@/components/base/BaseInput.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'

/** A temporary password the backend returns only once, with a copy button and handover note. */
const props = defineProps<{
  password: string
  username: string
}>()

const copied = ref(false)
const input = ref<HTMLElement | null>(null)

async function copy() {
  try {
    await navigator.clipboard.writeText(props.password)
    copied.value = true
  } catch {
    // Clipboard blocked (e.g. no HTTPS): select the text so it can be copied by hand
    input.value?.querySelector('input')?.select()
  }
}
</script>

<template>
  <div class="temporary-password">
    <BaseNotice>
      Das vorläufige Passwort für <strong>{{ username }}</strong> ist nur jetzt sichtbar. Gib es
      persönlich weiter; beim ersten Anmelden muss es geändert werden.
    </BaseNotice>

    <div ref="input" class="temporary-password__row">
      <BaseField label="Vorläufiges Passwort">
        <BaseInput :model-value="password" readonly spellcheck="false" autocomplete="off" />
      </BaseField>
      <!-- md: same height as the field next to it -->
      <BaseButton variant="secondary" @click="copy">
        <BaseIcon :icon="Copy" />
        {{ copied ? 'Kopiert' : 'Kopieren' }}
      </BaseButton>
    </div>
    <p class="sr-only" aria-live="polite">{{ copied ? 'Passwort kopiert' : '' }}</p>
  </div>
</template>

<style scoped>
.temporary-password {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
}

.temporary-password__row {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  gap: var(--space-sm);
}

.temporary-password__row > :first-child {
  flex: 1 1 14rem;
}
</style>
