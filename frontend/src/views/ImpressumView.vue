
<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink } from 'vue-router'

const { locale } = useI18n({ useScope: 'global' })
const isEnglish = computed(() => locale.value === 'en')

const content = computed(() => {
  if (isEnglish.value) {
    return {
      label: 'LEGAL INFORMATION',
      title: 'Legal notice.',
      intro: 'Legal information and contact details for the PRINT&BITE student company.',

      schoolTitle: '1. Institution',
      schoolIntro: 'PRINT&BITE is a student company at:',
      school: 'Vocational Schools I Lüneburg',
      address: 'Spillbrunnenweg 1, 21337 Lüneburg, Germany',

      contactTitle: '2. Contact',
      phoneLabel: 'Phone',
      emailLabel: 'Email',

      representationTitle: '3. Representation',
      representative: 'Principal Heiko Lüdemann',

      privacyTitle: '4. Privacy',
      privacyText: 'If this website allows users to enter personal or business information (such as email addresses, names or postal addresses), providing this information is voluntary.',
      privacyLink: 'Read our privacy policy',

      back: 'Back to homepage',
      privacy: 'Privacy policy',
    }
  }

  return {
    label: 'RECHTLICHE INFORMATIONEN',
    title: 'Impressum.',
    intro: 'Rechtliche Angaben und Kontaktinformationen zur Schülerfirma PRINT&BITE.',

    schoolTitle: '1. Institution',
    schoolIntro: 'PRINT&BITE ist eine Schülerfirma der:',
    school: 'Berufsbildende Schulen I Lüneburg',
    address: 'Spillbrunnenweg 1, 21337 Lüneburg',

    contactTitle: '2. Kontakt',
    phoneLabel: 'Telefon',
    emailLabel: 'E-Mail',

    representationTitle: '3. Vertretung',
    representative: 'Oberstudiendirektor Heiko Lüdemann',

    privacyTitle: '4. Datenschutz',
    privacyText: 'Sofern auf dieser Website die Möglichkeit zur Eingabe persönlicher oder geschäftlicher Daten (z. B. E-Mail-Adressen, Namen oder Anschriften) besteht, erfolgt die Angabe dieser Daten durch die Nutzerinnen und Nutzer freiwillig.',
    privacyLink: 'Zu unserer Datenschutzerklärung',

    back: 'Zurück zur Startseite',
    privacy: 'Datenschutzerklärung',
  }
})
</script>

<template>
  <main class="impressum-page">

    <section class="impressum-intro">
      <div class="impressum-intro-inner">
        <span class="impressum-label">{{ content.label }}</span>
        <h1>{{ content.title }}</h1>
        <p>{{ content.intro }}</p>
      </div>
    </section>

    <section class="impressum-content">
      <div class="impressum-content-inner">

        <article class="impressum-section">
          <h2>{{ content.schoolTitle }}</h2>
          <p>{{ content.schoolIntro }}</p>

          <div class="responsible-card">
            <strong>{{ content.school }}</strong>
            <p>{{ content.address }}</p>
          </div>
        </article>

        <article class="impressum-section">
          <h2>{{ content.contactTitle }}</h2>

          <p>
            {{ content.phoneLabel }}:
            <a href="tel:+49413199220600">04131 / 99 220 600</a>
          </p>

          <p>
            {{ content.emailLabel }}:
            <a href="mailto:info@bbs1-lueneburg.de">
              info@bbs1-lueneburg.de
            </a>
          </p>
        </article>

        <article class="impressum-section">
          <h2>{{ content.representationTitle }}</h2>
          <p>{{ content.representative }}</p>
        </article>

        <article class="impressum-section">
          <h2>{{ content.privacyTitle }}</h2>
          <p>{{ content.privacyText }}</p>

          <RouterLink to="/datenschutz" class="impressum-external-link">
            {{ content.privacyLink }} →
          </RouterLink>
        </article>

        <div class="impressum-footer-links">
          <RouterLink to="/datenschutz" class="impressum-external-link">
            {{ content.privacy }} →
          </RouterLink>

          <RouterLink to="/" class="impressum-back">
            ← {{ content.back }}
          </RouterLink>
        </div>

      </div>
    </section>
  </main>
</template>

<style scoped>
.impressum-page {
  background: #f5f4ef;
  color: #1e222c;
}

/* Intro – same structure as privacy page */
.impressum-intro {
  padding: 5.5rem 7% 4.5rem;
  background: #f5f4ef;
}

.impressum-intro-inner {
  max-width: 1100px;
  margin: 0 auto;
}

.impressum-label {
  display: inline-block;
  margin-bottom: 1.3rem;
  color: #777659;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 0.72rem;
  font-weight: 700;
  letter-spacing: 0.16em;
}

.impressum-intro h1 {
  margin: 0 0 1.2rem;
  color: #1e222c;
  font-family: "Best Swashed", Georgia, serif;
  font-size: clamp(3rem, 6vw, 5rem);
  font-weight: 700;
  line-height: 1.1;
}

.impressum-intro p {
  max-width: 650px;
  margin: 0;
  color: #626873;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 1rem;
  line-height: 1.8;
}

/* White content area – same as privacy page */
.impressum-content {
  padding: 4rem 7% 5rem;
  background: #ffffff;
}

.impressum-content-inner {
  max-width: 900px;
  margin: 0 auto;
}

.impressum-section {
  padding: 0 0 2rem;
  margin-bottom: 2rem;
  border-bottom: 1px solid #e8e7e1;
}

.impressum-section h2 {
  margin: 0 0 1rem;
  color: #1e222c;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 1.15rem;
  font-weight: 700;
}

.impressum-section p {
  margin: 0 0 0.9rem;
  color: #626873;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 0.93rem;
  line-height: 1.9;
}

.responsible-card {
  padding: 1.4rem 1.6rem;
  margin: 1.3rem 0 0;
  border-left: 3px solid #d9a477;
  border-radius: 0 8px 8px 0;
  background: #f5f4ef;
}

.responsible-card strong {
  display: block;
  margin-bottom: 0.5rem;
  color: #1e222c;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 0.98rem;
}

.responsible-card p {
  margin: 0.25rem 0;
}

.impressum-section a,
.impressum-external-link {
  color: #777659;
  font-weight: 700;
  text-decoration-color: #d9a477;
  text-underline-offset: 4px;
}

.impressum-external-link {
  display: inline-block;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 0.9rem;
}

.impressum-footer-links {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 1.5rem;
  padding-top: 0.5rem;
}

.impressum-back {
  color: #1e222c;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 0.9rem;
  font-weight: 700;
  text-decoration: none;
  transition: color 0.2s ease;
}

.impressum-back:hover {
  color: #777659;
}

/* Responsive */
@media (max-width: 700px) {
  .impressum-intro {
    padding: 4rem 1.5rem 3rem;
  }

  .impressum-content {
    padding: 3rem 1.5rem 4rem;
  }

  .impressum-intro h1 {
    font-size: 3rem;
  }

  .impressum-section h2 {
    font-size: 1.05rem;
  }

  .impressum-section p {
    font-size: 0.88rem;
  }

  .responsible-card {
    padding: 1.2rem;
  }

  .impressum-footer-links {
    align-items: flex-start;
    flex-direction: column;
  }
}
</style>
