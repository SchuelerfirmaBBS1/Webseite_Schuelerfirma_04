<script setup lang="ts">
import LegalPage from '@/components/LegalPage.vue'
import logoFull from '@/assets/brand/logo-full-dark.svg'
import teamLogo from '@/assets/images/vier-gewinnt-dark.svg'

// Text of the official BBS I Lüneburg Impressum (bbs1-lueneburg.de/impressum.html, read 2026-12-18),
// plus the notice about the student company, the image credits and who built the website.
</script>

<template>
  <LegalPage title="Impressum" updated="Dezember 2026">
    <p>
      PRINT&amp;BITE ist ein Schülerunternehmen der Klasse HA26B der Berufsbildenden Schulen I
      Lüneburg. Es ist ein Unterrichtsprojekt und kein eigenständiges Unternehmen.
    </p>

    <h2>Dies ist eine Seite der</h2>
    <address>
      Berufsbildende Schulen I Lüneburg<br />
      Spillbrunnenweg 1<br />
      21337 Lüneburg<br />
      <br />
      Telefon: <a href="tel:+49413199220600">04131 / 99 220 600</a><br />
      E-Mail: <a href="mailto:info@bbs1-lueneburg.de">info@bbs1-lueneburg.de</a>
    </address>

    <h3>Vertretung</h3>
    <p>Oberstudiendirektor Heiko Lüdemann</p>

    <!-- Full logo, dark version for the white page (styleguide logo rules, min. 200px wide) -->
    <img :src="logoFull" alt="PRINT&BITE – ein Schülerunternehmen der BBS I Lüneburg" class="site-logo" />

    <h2>Datenschutz</h2>
    <p>
      Sofern innerhalb dieser Homepage die Möglichkeit zur Eingabe persönlicher oder geschäftlicher
      Daten (E-Mail-Adressen, Namen, Anschriften) besteht, so erfolgt die Preisgabe dieser Daten
      seitens des Nutzers ausdrücklich auf freiwilliger Basis.
      <RouterLink to="/datenschutz">Datenschutzbestimmungen</RouterLink>
    </p>

    <h2>Bildnachweis</h2>
    <ul>
      <li>Fotos vom Verkaufsstand, von den Produkten und vom Team: PRINT&amp;BITE, Klasse HA26B</li>
      <li>Produktbild des 3D-Druckers: Bambu Lab</li>
      <li>
        Laugenbrezeln (Über uns, Bite):
        <a href="https://unsplash.com/photos/a-basket-full-of-pretzels-sitting-on-top-of-a-table-Bxo33Q-YUjM" target="_blank" rel="noopener noreferrer">Sven Mieke auf Unsplash</a>,
        <a href="https://unsplash.com/license" target="_blank" rel="noopener noreferrer">Unsplash-Lizenz</a>
      </li>
      <li>
        Pizzaschnecken (Produkte):
        <a href="https://www.pexels.com/photo/ham-and-cheese-pastries-24375977/" target="_blank" rel="noopener noreferrer">Hert Niks auf Pexels</a>,
        <a href="https://www.pexels.com/license/" target="_blank" rel="noopener noreferrer">Pexels-Lizenz</a>
      </li>
    </ul>

    <h2>Website &amp; Programmierung</h2>
    <p>Diese Website hat das Team Vier Gewinnt im Rahmen des Unterrichts an der BBS I Lüneburg gestaltet und programmiert.</p>
    <img :src="teamLogo" alt="Vier Gewinnt" class="team-logo" width="596" height="217" />
  </LegalPage>
</template>

<style scoped>
.site-logo {
  width: 220px;
  height: auto;
  margin-top: var(--space-sm);
}

.team-logo {
  width: 12rem;
  height: auto;
  margin-top: var(--space-xs);
}
</style>
