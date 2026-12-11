<script setup lang="ts">
import LegalPage from '@/components/LegalPage.vue'

// PLACEHOLDER: the "[PLATZHALTER ...]" parts need the school's data (bbs1-lueneburg.de/datenschutz)
// and a check by the school's data protection officer before release.
// The technical facts below match the code as of 2026-12-11: cookies from backend
// AuthenticationExtensions/CsrfProtectionExtensions (session 30 min idle, max. 8 h), contact form
// fields from ContactRequest (branch feature/backend-contact-email), no analytics, no external fonts.
// Update this page whenever the site starts processing data in a new way.
</script>

<template>
  <LegalPage title="Datenschutz" updated="Dezember 2026">
    <h2>Das Wichtigste in Kürze</h2>
    <p>
      Wir erheben auf dieser Seite so wenige Daten wie möglich. Es gibt keine Werbung, kein
      Tracking und keine Analyse-Werkzeuge. Personenbezogene Daten verarbeiten wir nur, wenn du
      uns über das Kontaktformular schreibst oder wenn sich unser Team anmeldet.
    </p>

    <h2>Verantwortliche Stelle</h2>
    <address>
      Berufsbildende Schulen I Lüneburg<br />
      Spillbrunnenweg 1<br />
      21337 Lüneburg<br />
      E-Mail: [PLATZHALTER: E-Mail-Adresse der Schule]
    </address>

    <h2>Datenschutzbeauftragte Person</h2>
    <p>[PLATZHALTER: Name und Kontakt der oder des Datenschutzbeauftragten der Schule]</p>

    <h2>Aufruf der Webseite</h2>
    <p>
      Wenn du diese Seite aufrufst, überträgt dein Browser technisch notwendige Daten an unseren
      Server, zum Beispiel deine IP-Adresse, die aufgerufene Adresse, Datum und Uhrzeit. Ohne
      diese Daten kann die Seite nicht ausgeliefert werden. Die Verbindung ist per HTTPS
      verschlüsselt. Rechtsgrundlage ist Art. 6 Abs. 1 lit. e DSGVO in Verbindung mit dem
      Niedersächsischen Schulgesetz.
    </p>
    <p>
      [PLATZHALTER: Hosting-Anbieter oder Server der Schule, und ob und wie lange
      Server-Protokolle gespeichert werden]
    </p>

    <h2>Kontaktformular</h2>
    <p>
      Wenn du uns über das Kontaktformular schreibst, speichern wir deinen Vor- und Nachnamen,
      deine E-Mail-Adresse, den Betreff, deine Nachricht und den Zeitpunkt. Wir nutzen diese
      Daten nur, um deine Anfrage zu beantworten. Die Nachricht wird zusätzlich per E-Mail an das
      Team von PRINT&amp;BITE weitergeleitet. Zum Schutz vor massenhaften Anfragen wird deine
      IP-Adresse kurzzeitig gezählt, aber nicht gespeichert.
    </p>
    <p>
      Wir löschen deine Anfrage, sobald sie erledigt ist, spätestens nach
      [PLATZHALTER: Löschfrist].
    </p>

    <h2>Cookies</h2>
    <p>
      Für Besucherinnen und Besucher setzt diese Seite nur ein Sicherheits-Cookie, wenn du ein
      Formular abschickst. Es schützt vor gefälschten Anfragen (Cross-Site Request Forgery).
      Mitglieder unseres Teams erhalten nach der Anmeldung zusätzlich ein Sitzungs-Cookie. Es
      endet nach 30 Minuten ohne Aktivität, spätestens nach 8 Stunden, oder beim Abmelden.
    </p>
    <p>
      Diese Cookies sind technisch notwendig und brauchen deshalb keine Einwilligung (§ 25 Abs. 2
      TDDDG). Wir setzen keine Cookies zu Werbe- oder Analysezwecken.
    </p>

    <h2>Deine Rechte</h2>
    <p>Du hast das Recht auf</p>
    <ul>
      <li>Auskunft über deine gespeicherten Daten (Art. 15 DSGVO),</li>
      <li>Berichtigung falscher Daten (Art. 16 DSGVO),</li>
      <li>Löschung (Art. 17 DSGVO) und Einschränkung der Verarbeitung (Art. 18 DSGVO),</li>
      <li>Widerspruch gegen die Verarbeitung (Art. 21 DSGVO).</li>
    </ul>
    <p>Schreib uns dafür einfach an die oben genannte Adresse.</p>

    <h2>Beschwerderecht</h2>
    <p>
      Du kannst dich bei einer Datenschutz-Aufsichtsbehörde beschweren, zum Beispiel bei der
      zuständigen Behörde in Niedersachsen:
    </p>
    <address>
      Die Landesbeauftragte für den Datenschutz Niedersachsen<br />
      [PLATZHALTER: Anschrift, vor Veröffentlichung prüfen]
    </address>
  </LegalPage>
</template>
