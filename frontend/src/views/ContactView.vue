<script setup lang="ts">
/**
 * Contact page (/kontakt, issue #6): the contact form and where to find us.
 * Sends to POST /api/public/contact-requests; the team reads the requests in the admin area
 * (Kontaktanfragen) and gets a notification mail at the address set there. 400 and 429 are handled.
 */
import { nextTick, reactive, ref, useTemplateRef } from 'vue'
import { MapPin } from '@lucide/vue'
import {
  CONTACT_LIMITS,
  sendContactRequest,
  type ContactFieldErrors,
  type ContactForm,
} from '@/api/contact'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseCheckbox from '@/components/base/BaseCheckbox.vue'
import BaseField from '@/components/base/BaseField.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseInfoCard from '@/components/base/BaseInfoCard.vue'
import BaseInput from '@/components/base/BaseInput.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import BaseTextarea from '@/components/base/BaseTextarea.vue'
import LocationMap from '@/components/LocationMap.vue'

const ROUTE_URL =
  'https://www.google.com/maps/dir/?api=1&destination=BBS+I+L%C3%BCneburg%2C+Spillbrunnenweg+1%2C+21337+L%C3%BCneburg'

/** Only a rough check; the backend decides what it can send to */
const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

function emptyForm(): ContactForm {
  return { firstName: '', lastName: '', email: '', subject: '', message: '' }
}

const form = reactive<ContactForm>(emptyForm())
/** Honeypot: hidden from people, bots fill it in; sent along so the backend can drop those requests */
const website = ref('')
/** Privacy consent; required before sending, not sent to the backend */
const consent = ref(false)
const consentError = ref('')
const errors = ref<ContactFieldErrors>({})
const formError = ref('')
const sending = ref(false)
const sent = ref(false)
const formElement = useTemplateRef<HTMLFormElement>('formElement')

function validate(): ContactFieldErrors {
  const found: ContactFieldErrors = {}
  for (const key of Object.keys(CONTACT_LIMITS) as (keyof ContactForm)[]) {
    const value = form[key].trim()
    if (!value) {
      found[key] = 'Bitte ausfüllen.'
    } else if (value.length > CONTACT_LIMITS[key]) {
      found[key] = `Höchstens ${CONTACT_LIMITS[key]} Zeichen.`
    }
  }
  if (!found.email && !EMAIL_PATTERN.test(form.email.trim())) {
    found.email = 'Bitte gib eine gültige E-Mail-Adresse an, z. B. name@beispiel.de.'
  }
  return found
}

async function focusFirstError() {
  await nextTick()
  formElement.value?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
}

async function submit() {
  formError.value = ''
  errors.value = validate()
  consentError.value = consent.value ? '' : 'Bitte stimme der Speicherung deiner Angaben zu.'
  if (Object.keys(errors.value).length > 0 || consentError.value) {
    await focusFirstError()
    return
  }

  sending.value = true
  try {
    const trimmed: ContactForm = {
      firstName: form.firstName.trim(),
      lastName: form.lastName.trim(),
      email: form.email.trim(),
      subject: form.subject.trim(),
      message: form.message.trim(),
    }
    const result = await sendContactRequest(trimmed, website.value)
    if (result.ok) {
      sent.value = true
    } else if (result.reason === 'invalid') {
      errors.value = result.errors
      if (Object.keys(result.errors).length > 0) {
        await focusFirstError()
      } else {
        formError.value = 'Deine Nachricht konnte nicht gesendet werden. Bitte prüfe deine Angaben.'
      }
    } else {
      formError.value = 'Zu viele Anfragen, bitte später erneut versuchen.'
    }
  } catch {
    formError.value =
      'Deine Nachricht konnte gerade nicht gesendet werden. Bitte versuch es später noch einmal.'
  } finally {
    sending.value = false
  }
}

function writeAnother() {
  Object.assign(form, emptyForm())
  consent.value = false
  consentError.value = ''
  errors.value = {}
  sent.value = false
}
</script>

<template>
  <main>
    <BaseSection as="header" tone="cream">
      <!-- DOM order = phone order: heading, form, then address and map; from 64rem the form moves
           to the right column next to heading and address (grid areas) -->
      <div class="contact">
        <BaseHeading :level="1" eyebrow="Kontakt" title="Schreib uns." class="contact__heading">
          <p>
            Du hast eine Frage zu unseren Produkten, möchtest etwas bestellen oder uns an deinen Stand
            einladen? Schick uns eine Nachricht, wir melden uns per E-Mail bei dir.
          </p>
        </BaseHeading>

        <div class="contact__card">
          <div v-if="sent" class="contact__sent">
            <BaseNotice>
              Danke für deine Nachricht! Wir melden uns so bald wie möglich per E-Mail bei dir.
            </BaseNotice>
            <BaseButton variant="secondary" @click="writeAnother">Weitere Nachricht schreiben</BaseButton>
          </div>

          <form
            v-else
            ref="formElement"
            class="contact-form"
            novalidate
            aria-label="Kontaktformular"
            @submit.prevent="submit"
          >
            <div class="contact-form__names">
              <BaseField label="Vorname" required :error="errors.firstName">
                <BaseInput
                  v-model="form.firstName"
                  autocomplete="given-name"
                  :maxlength="CONTACT_LIMITS.firstName"
                />
              </BaseField>
              <BaseField label="Nachname" required :error="errors.lastName">
                <BaseInput
                  v-model="form.lastName"
                  autocomplete="family-name"
                  :maxlength="CONTACT_LIMITS.lastName"
                />
              </BaseField>
            </div>

            <BaseField label="E-Mail" required :error="errors.email">
              <BaseInput
                v-model="form.email"
                type="email"
                autocomplete="email"
                :maxlength="CONTACT_LIMITS.email"
              />
            </BaseField>

            <BaseField label="Betreff" required :error="errors.subject">
              <BaseInput v-model="form.subject" :maxlength="CONTACT_LIMITS.subject" />
            </BaseField>

            <BaseField
              label="Nachricht"
              required
              :hint="`Höchstens ${CONTACT_LIMITS.message} Zeichen (noch ${CONTACT_LIMITS.message - form.message.length})`"
              :error="errors.message"
            >
              <BaseTextarea v-model="form.message" :rows="6" :maxlength="CONTACT_LIMITS.message" />
            </BaseField>

            <!-- Honeypot (issue #6): off screen instead of display:none, so bots still fill it in -->
            <div class="contact-form__trap" aria-hidden="true">
              <label for="contact-website">Webseite</label>
              <input
                id="contact-website"
                v-model="website"
                type="text"
                name="website"
                tabindex="-1"
                autocomplete="off"
              />
            </div>

            <BaseCheckbox v-model="consent" required :error="consentError" class="contact-form__privacy">
              Ich bin einverstanden, dass meine Angaben zur Beantwortung meiner Anfrage gespeichert werden.
              Mehr dazu in unserer <RouterLink to="/datenschutz">Datenschutzerklärung</RouterLink>.
            </BaseCheckbox>

            <BaseNotice v-if="formError" tone="error">{{ formError }}</BaseNotice>

            <div>
              <BaseButton type="submit" :loading="sending">Nachricht senden</BaseButton>
            </div>
          </form>
        </div>

        <BaseInfoCard label="Hier findest du uns" :icon="MapPin" class="contact__address">
          BBS I Lüneburg
          <template #detail>
            Spillbrunnenweg 1<br />21337 Lüneburg<br />
            <BaseButton
              variant="text"
              size="sm"
              :href="ROUTE_URL"
              target="_blank"
              rel="noopener noreferrer"
            >
              Route planen
            </BaseButton>
          </template>
          <template #media>
            <LocationMap class="contact__map" />
          </template>
        </BaseInfoCard>
      </div>
    </BaseSection>
  </main>
</template>

<style scoped>
/* Phones: heading, form, then address and map (DOM order). From 64rem heading and address
   on the left, the form on the right over both rows; the second row takes the extra height,
   so the address stays right below the heading */
.contact {
  display: grid;
  gap: var(--space-lg);
}

@media (min-width: 64rem) {
  .contact {
    grid-template-columns: minmax(0, 2fr) minmax(0, 3fr);
    grid-template-rows: auto 1fr;
    grid-template-areas:
      'heading form'
      'address form';
    gap: var(--space-md) var(--space-lg);
    align-items: start;
  }

  .contact__heading {
    grid-area: heading;
  }

  .contact__card {
    grid-area: form;
  }

  .contact__address {
    grid-area: address;
  }
}

.contact__map {
  height: auto;
  aspect-ratio: 4 / 3;
}

.contact__card {
  padding: var(--space-md);
  border: var(--border);
  border-radius: var(--radius-md);
  background: var(--color-white);
}

.contact__sent,
.contact-form {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
}

.contact__sent {
  align-items: flex-start;
}

/* First and last name side by side from 48rem (the card is wide enough there in both layouts) */
.contact-form__names {
  display: grid;
  gap: var(--space-md);
}

@media (min-width: 48rem) {
  .contact-form__names {
    grid-template-columns: 1fr 1fr;
  }
}

.contact-form__trap {
  position: absolute;
  left: -10000px;
  width: 1px;
  height: 1px;
  overflow: hidden;
}

.contact-form__privacy a {
  color: var(--color-blue);
  text-decoration: underline;
}
</style>
