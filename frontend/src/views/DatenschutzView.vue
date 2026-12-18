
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
      title: 'Privacy policy.',
      intro: 'Information about how personal data is processed when using the PRINT&BITE website.',

      responsibleTitle: '1. Controller',
      responsibleText: 'The controller responsible for data processing in connection with this website is:',
      school: 'Vocational Schools I Lüneburg',
      address: 'Spillbrunnenweg 1, 21337 Lüneburg, Germany',
      emailLabel: 'Email',
      responsibleNote: 'The BBS I Lüneburg is the responsible institution for the PRINT&BITE student company. This information must be confirmed by the school before the website is published.',

      logsTitle: '2. Access to the website and server log files',
      logsText: 'The website is currently only operated locally for development and testing purposes. No public hosting provider has been selected yet. When the website is published, this section will be updated to explain which technical access data is processed, for what purpose and for how long it is stored.',

      languageTitle: '3. Language settings',
      languageText: 'The website offers German and English language settings. Your selected language is stored locally in your browser using localStorage. This information is not transmitted to a server by this function. You can delete it at any time by clearing your browser data.',

      contactTitle: '4. Contact form',
      contactText: 'The contact form is planned to collect the following information: first name, last name, email address, subject and message. Once the form is connected, the information will be sent by email to the school email address of the teacher responsible for supervising PRINT&BITE.',
      contactStorage: 'The information will not be stored in a separate PRINT&BITE database. The email will be processed in the recipient’s school mailbox. The school must confirm the applicable legal basis, access permissions and retention period before the form is activated.',
      contactNote: 'The contact form is not yet connected while the website is being developed locally.',

      mapsTitle: '5. Google Maps',
      mapsText: 'The website includes an optional Google Maps map showing the location of BBS I Lüneburg. The map is not loaded automatically. It is only loaded after you actively click the “Show map” button. When you do so, a connection to Google is established and personal data, such as your IP address, may be transmitted to Google.',
      mapsProvider: 'Provider: Google Ireland Limited, Gordon House, Barrow Street, Dublin 4, Ireland.',
      mapsLink: 'Google Privacy Policy',

      cookiesTitle: '6. Cookies and similar technologies',
      cookiesText: 'According to the current development status, the website does not use analytics or marketing tools and does not intentionally set analytics or advertising cookies. The language setting is stored locally in your browser. Google Maps is only loaded after your active click.',

      sharingTitle: '7. Sharing of data',
      sharingText: 'Personal data is only shared with recipients where this is necessary for the operation of the website or the processing of your request, or where there is a legal obligation. Further details about technical service providers will be added when the website is published.',

      rightsTitle: '8. Your rights',
      rightsIntro: 'Subject to the applicable legal requirements, you have the following rights:',
      rights: [
        'Right of access to your personal data',
        'Right to rectification of inaccurate data',
        'Right to erasure',
        'Right to restriction of processing',
        'Right to data portability',
        'Right to object to certain processing',
        'Right to lodge a complaint with a data protection supervisory authority'
      ],
      rightsContact: 'To exercise your rights, please contact the responsible institution using the contact details above.',

      changesTitle: '9. Updates to this privacy policy',
      changesText: 'This privacy policy will be reviewed and updated when the website is published or when its technical functions or data processing procedures change.',

      back: 'Back to homepage',
      imprint: 'Legal notice'
    }
  }

  return {
    label: 'RECHTLICHE INFORMATIONEN',
    title: 'Datenschutz.',
    intro: 'Informationen darüber, wie personenbezogene Daten bei der Nutzung der PRINT&BITE-Website verarbeitet werden.',

    responsibleTitle: '1. Verantwortliche Stelle',
    responsibleText: 'Verantwortlich für die Datenverarbeitung im Zusammenhang mit dieser Website ist:',
    school: 'Berufsbildende Schulen I Lüneburg',
    address: 'Spillbrunnenweg 1, 21337 Lüneburg',
    emailLabel: 'E-Mail',
    responsibleNote: 'Die BBS I Lüneburg ist die verantwortliche Institution für die Schülerfirma PRINT&BITE. Diese Angabe muss vor der Veröffentlichung der Website durch die Schule bestätigt werden.',

    logsTitle: '2. Aufruf der Website und Server-Logfiles',
    logsText: 'Die Website wird derzeit ausschließlich lokal zu Entwicklungs- und Testzwecken betrieben. Ein öffentlicher Hostinganbieter wurde noch nicht festgelegt. Nach der Veröffentlichung wird dieser Abschnitt um Angaben zu den verarbeiteten technischen Zugriffsdaten, dem Zweck der Verarbeitung und den Speicherfristen ergänzt.',

    languageTitle: '3. Spracheinstellungen',
    languageText: 'Die Website bietet eine deutsche und englische Sprachversion. Die ausgewählte Sprache wird mithilfe von localStorage lokal in deinem Browser gespeichert. Diese Information wird durch diese Funktion nicht an einen Server übertragen. Du kannst sie jederzeit löschen, indem du die Browserdaten löschst.',

    contactTitle: '4. Kontaktformular',
    contactText: 'Über das Kontaktformular sollen folgende Angaben erhoben werden: Vorname, Nachname, E-Mail-Adresse, Betreff und Nachricht. Sobald das Formular angeschlossen ist, werden diese Angaben per E-Mail an die schulische E-Mail-Adresse der für PRINT&BITE zuständigen betreuenden Lehrkraft übermittelt.',
    contactStorage: 'Eine zusätzliche Speicherung in einer eigenen PRINT&BITE-Datenbank ist nicht vorgesehen. Die Nachricht wird im schulischen E-Mail-Postfach des Empfängers verarbeitet. Die Schule muss vor Aktivierung des Formulars die Rechtsgrundlage, die Zugriffsberechtigungen und die Aufbewahrungsdauer bestätigen.',
    contactNote: 'Während der lokalen Entwicklungsphase ist das Kontaktformular noch nicht angeschlossen.',

    mapsTitle: '5. Google Maps',
    mapsText: 'Auf der Website kann eine Karte von Google Maps mit dem Standort der BBS I Lüneburg aufgerufen werden. Die Karte wird nicht automatisch geladen. Sie wird erst eingebunden, wenn du aktiv auf den Button „Karte anzeigen“ klickst. Dadurch wird eine Verbindung zu Google hergestellt. Dabei können personenbezogene Daten, insbesondere deine IP-Adresse, an Google übertragen werden.',
    mapsProvider: 'Anbieter: Google Ireland Limited, Gordon House, Barrow Street, Dublin 4, Irland.',
    mapsLink: 'Datenschutzerklärung von Google',

    cookiesTitle: '6. Cookies und ähnliche Technologien',
    cookiesText: 'Nach aktuellem Entwicklungsstand verwendet die Website keine Analyse- oder Marketingtools und setzt bewusst keine Analyse- oder Werbe-Cookies ein. Die Spracheinstellung wird lokal im Browser gespeichert. Google Maps wird erst nach deinem aktiven Klick geladen.',

    sharingTitle: '7. Weitergabe von Daten',
    sharingText: 'Personenbezogene Daten werden nur an Empfänger weitergegeben, soweit dies für den Betrieb der Website oder die Bearbeitung deiner Anfrage erforderlich ist oder eine gesetzliche Verpflichtung besteht. Angaben zu technischen Dienstleistern werden ergänzt, sobald die Website veröffentlicht wird.',

    rightsTitle: '8. Deine Rechte',
    rightsIntro: 'Im Rahmen der gesetzlichen Voraussetzungen hast du folgende Rechte:',
    rights: [
      'Recht auf Auskunft über deine personenbezogenen Daten',
      'Recht auf Berichtigung unrichtiger Daten',
      'Recht auf Löschung',
      'Recht auf Einschränkung der Verarbeitung',
      'Recht auf Datenübertragbarkeit',
      'Recht auf Widerspruch gegen bestimmte Verarbeitungen',
      'Recht auf Beschwerde bei einer Datenschutzaufsichtsbehörde'
    ],
    rightsContact: 'Wenn du deine Rechte ausüben möchtest, wende dich bitte über die oben genannten Kontaktdaten an die verantwortliche Stelle.',

    changesTitle: '9. Aktualität dieser Datenschutzerklärung',
    changesText: 'Diese Datenschutzerklärung wird bei der Veröffentlichung der Website sowie bei Änderungen der technischen Funktionen oder der Datenverarbeitung überprüft und aktualisiert.',

    back: 'Zurück zur Startseite',
    imprint: 'Impressum'
  }
})
</script>

<template>
  <main class="privacy-page">
    <section class="privacy-intro">
      <div class="privacy-intro-inner">
        <span class="privacy-label">{{ content.label }}</span>

        <h1>{{ content.title }}</h1>

        <p>{{ content.intro }}</p>
      </div>
    </section>

    <section class="privacy-content">
      <div class="privacy-content-inner">

        <article class="privacy-section">
          <h2>{{ content.responsibleTitle }}</h2>
          <p>{{ content.responsibleText }}</p>

          <div class="responsible-card">
            <strong>{{ content.school }}</strong>
            <p>{{ content.address }}</p>
            <p>
              {{ content.emailLabel }}:
              <a href="mailto:datenschutz@bbs1-lueneburg.de">
                datenschutz@bbs1-lueneburg.de
              </a>
            </p>
          </div>

          <p class="privacy-note">{{ content.responsibleNote }}</p>
        </article>

        <article class="privacy-section">
          <h2>{{ content.logsTitle }}</h2>
          <p>{{ content.logsText }}</p>
        </article>

        <article class="privacy-section">
          <h2>{{ content.languageTitle }}</h2>
          <p>{{ content.languageText }}</p>
        </article>

        <article class="privacy-section">
          <h2>{{ content.contactTitle }}</h2>
          <p>{{ content.contactText }}</p>
          <p>{{ content.contactStorage }}</p>
          <p class="privacy-note">{{ content.contactNote }}</p>
        </article>

        <article class="privacy-section">
          <h2>{{ content.mapsTitle }}</h2>
          <p>{{ content.mapsText }}</p>
          <p>{{ content.mapsProvider }}</p>
          <a
            href="https://policies.google.com/privacy?hl=de"
            target="_blank"
            rel="noopener noreferrer"
            class="privacy-external-link"
          >
            {{ content.mapsLink }} ↗
          </a>
        </article>

        <article class="privacy-section">
          <h2>{{ content.cookiesTitle }}</h2>
          <p>{{ content.cookiesText }}</p>
        </article>

        <article class="privacy-section">
          <h2>{{ content.sharingTitle }}</h2>
          <p>{{ content.sharingText }}</p>
        </article>

        <article class="privacy-section">
          <h2>{{ content.rightsTitle }}</h2>
          <p>{{ content.rightsIntro }}</p>

          <ul>
            <li v-for="right in content.rights" :key="right">
              {{ right }}
            </li>
          </ul>

          <p>{{ content.rightsContact }}</p>
        </article>

        <article class="privacy-section">
          <h2>{{ content.changesTitle }}</h2>
          <p>{{ content.changesText }}</p>
        </article>

        <div class="privacy-footer-links">
          <RouterLink to="/impressum" class="privacy-external-link">
            {{ content.imprint }} →
          </RouterLink>

          <RouterLink to="/" class="privacy-back">
            ← {{ content.back }}
          </RouterLink>
        </div>

      </div>
    </section>
  </main>
</template>

<style scoped>
.privacy-page {
  background: #f5f4ef;
  color: #1e222c;
}

/* Intro */
.privacy-intro {
  padding: 5.5rem 7% 4.5rem;
  background: #f5f4ef;
}

.privacy-intro-inner {
  max-width: 1100px;
  margin: 0 auto;
}

.privacy-label {
  display: inline-block;
  margin-bottom: 1.3rem;
  color: #777659;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 0.72rem;
  font-weight: 700;
  letter-spacing: 0.16em;
}

.privacy-intro h1 {
  margin: 0 0 1.2rem;
  color: #1e222c;
  font-family: "Best Swashed", Georgia, serif;
  font-size: clamp(3rem, 6vw, 5rem);
  font-weight: 700;
  line-height: 1.1;
}

.privacy-intro p {
  max-width: 650px;
  margin: 0;
  color: #626873;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 1rem;
  line-height: 1.8;
}

/* Content */
.privacy-content {
  padding: 4rem 7% 5rem;
  background: #ffffff;
}

.privacy-content-inner {
  max-width: 900px;
  margin: 0 auto;
}

.privacy-section {
  padding: 0 0 2rem;
  margin-bottom: 2rem;
  border-bottom: 1px solid #e8e7e1;
}

.privacy-section h2 {
  margin: 0 0 1rem;
  color: #1e222c;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 1.15rem;
  font-weight: 700;
}

.privacy-section p,
.privacy-section li {
  color: #626873;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 0.93rem;
  line-height: 1.9;
}

.privacy-section p {
  margin: 0 0 0.9rem;
}

.privacy-section ul {
  padding-left: 1.4rem;
  margin: 0.5rem 0 1rem;
}

.privacy-section li {
  padding-left: 0.3rem;
  margin-bottom: 0.35rem;
}

.responsible-card {
  padding: 1.4rem 1.6rem;
  margin: 1.3rem 0;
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

.responsible-card a,
.privacy-external-link {
  color: #777659;
  font-weight: 700;
  text-decoration-color: #d9a477;
  text-underline-offset: 4px;
}

.privacy-note {
  padding: 1rem 1.2rem;
  border-radius: 7px;
  background: #f5f4ef;
  color: #777659 !important;
  font-size: 0.85rem !important;
}

.privacy-external-link {
  display: inline-block;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 0.9rem;
}

.privacy-footer-links {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 1.5rem;
  padding-top: 0.5rem;
}

.privacy-back {
  color: #1e222c;
  font-family: "Trebuchet MS", sans-serif;
  font-size: 0.9rem;
  font-weight: 700;
  text-decoration: none;
  transition: color 0.2s ease;
}

.privacy-back:hover {
  color: #777659;
}

/* Responsive */
@media (max-width: 700px) {
  .privacy-intro {
    padding: 4rem 1.5rem 3rem;
  }

  .privacy-content {
    padding: 3rem 1.5rem 4rem;
  }

  .privacy-intro h1 {
    font-size: 3rem;
  }

  .privacy-section h2 {
    font-size: 1.05rem;
  }

  .privacy-section p,
  .privacy-section li {
    font-size: 0.88rem;
  }

  .responsible-card {
    padding: 1.2rem;
  }

  .privacy-footer-links {
    align-items: flex-start;
    flex-direction: column;
  }
}
</style>
