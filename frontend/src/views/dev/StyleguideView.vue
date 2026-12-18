<script setup lang="ts">
/**
 * Living style guide: every design token and base component in all variants.
 * Only available on the dev server (/styleguide), never in production builds.
 */
import { computed, reactive, ref } from 'vue'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseModal from '@/components/base/BaseModal.vue'
import BaseField from '@/components/base/BaseField.vue'
import BaseInput from '@/components/base/BaseInput.vue'
import BaseTextarea from '@/components/base/BaseTextarea.vue'
import BaseSelect from '@/components/base/BaseSelect.vue'
import BaseCheckbox from '@/components/base/BaseCheckbox.vue'
import BaseNotice from '@/components/base/BaseNotice.vue'
import BaseTable, { type TableColumn } from '@/components/base/BaseTable.vue'
import BaseSection from '@/components/base/BaseSection.vue'
import BaseHeading from '@/components/base/BaseHeading.vue'
import BaseImage from '@/components/base/BaseImage.vue'
import BaseFrame from '@/components/base/BaseFrame.vue'
import BaseMediaText from '@/components/base/BaseMediaText.vue'
import BaseCard from '@/components/base/BaseCard.vue'
import BaseBlob from '@/components/base/BaseBlob.vue'
import BaseSticker from '@/components/base/BaseSticker.vue'
import BaseDecor from '@/components/base/BaseDecor.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import BaseIconBadge from '@/components/base/BaseIconBadge.vue'
import BaseInfoCard from '@/components/base/BaseInfoCard.vue'
import BaseFeatureList, { type FeatureItem } from '@/components/base/BaseFeatureList.vue'
import BaseEventList from '@/components/base/BaseEventList.vue'
import BaseCardGrid from '@/components/base/BaseCardGrid.vue'
import BaseSectionHead from '@/components/base/BaseSectionHead.vue'
import BaseLightbox from '@/components/base/BaseLightbox.vue'
import BasePolaroid from '@/components/base/BasePolaroid.vue'
import BaseDateSticker from '@/components/base/BaseDateSticker.vue'
import BaseShape from '@/components/base/BaseShape.vue'
import BaseSlider from '@/components/base/BaseSlider.vue'
import BaseExpandButton from '@/components/base/BaseExpandButton.vue'
import {
  ArrowDown,
  ArrowLeft,
  ArrowRight,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  ArrowUp,
  ArrowUpRight,
  CalendarDays,
  Check,
  CircleAlert,
  Clock,
  Cookie,
  Copy,
  Croissant,
  Hammer,
  ImagePlus,
  Images,
  Inbox,
  Info,
  KeyRound,
  LayoutDashboard,
  LogOut,
  Mail,
  Map as MapIcon,
  MapPin,
  Menu,
  MoonStar,
  Package,
  Pencil,
  Phone,
  Plus,
  Printer,
  Search,
  Settings,
  Sun,
  Trash2,
  UserPlus,
  Users,
  House,
  Store,
  Lightbulb,
  X,
} from '@lucide/vue'

// One sample photo for every image demo (from the project documentation), only bundled with this dev page
import samplePhoto from './images/holzprodukte.jpg'

// Logo set (vector): text = wordmark + subtitle, mark = printer, full = both
import logoTextDark from '@/assets/brand/logo-text-dark.svg'
import logoTextLight from '@/assets/brand/logo-text-light.svg'
import logoMarkDark from '@/assets/brand/logo-mark-dark.svg'
import logoMarkLight from '@/assets/brand/logo-mark-light.svg'
import logoFullDark from '@/assets/brand/logo-full-dark.svg'
import logoFullLight from '@/assets/brand/logo-full-light.svg'
// Logo of Vier Gewinnt GmbH, the IT company building this website (not PRINT&BITE); only bundled with this dev page
import teamLogoDark from './images/vier-gewinnt-dark.svg'
import teamLogoLight from './images/vier-gewinnt-light.svg'

const colors = [
  { name: 'Blau (Primär)', token: '--color-blue', use: 'Buttons, Hervorhebungen, Schatten, Rahmen' },
  { name: 'Dunkelblau (Kontrast)', token: '--color-ink', use: 'Alle Texte, Header, Footer' },
  { name: 'Grau (Sekundär)', token: '--color-grey', use: 'Linien, Feldränder, nie für Text' },
  { name: 'Salbei (Akzent)', token: '--color-sage', use: 'Deko: Blobs, Platten, nie für Text' },
  { name: 'Terrakotta (Signal)', token: '--color-terracotta', use: 'Call-to-Actions, Sterne, Sticker' },
  { name: 'Creme', token: '--color-cream', use: 'Seitenhintergrund' },
  { name: 'Weiß', token: '--color-white', use: 'Karten, Felder, helle Abschnitte' },
  { name: 'Fehler', token: '--color-error', use: 'Nur Formularfehler' },
  { name: 'Platzhalter', token: '--color-placeholder', use: 'Nur Platzhaltertext in Feldern und Bildern' },
]

// WCAG 2.2 contrast of every text/background pair we use. AA: 4.5:1 for normal text,
// 3:1 for large text (from 24px, or 18.5px bold) and for borders of controls
const contrastPairs = [
  { fg: '--color-ink', bg: '--color-cream', ratio: '14,1', use: 'Fließtext, Überschriften, Eyebrows' },
  { fg: '--color-ink', bg: '--color-white', ratio: '15,9', use: 'Text auf Karten, Feldern, Modals' },
  { fg: '--color-white', bg: '--color-ink', ratio: '15,9', use: 'Text auf Header, Footer, dunklen Abschnitten' },
  { fg: '--color-blue', bg: '--color-cream', ratio: '5,3', use: 'Links, Hervorhebung in Überschriften' },
  { fg: '--color-blue', bg: '--color-white', ratio: '6,0', use: 'Links auf hellen Flächen' },
  { fg: '--color-white', bg: '--color-blue', ratio: '6,0', use: 'Primary-Button, blauer Sticker' },
  { fg: '--color-ink', bg: '--color-terracotta', ratio: '7,2', use: 'Accent-Button, Terrakotta-Sticker' },
  { fg: '--color-terracotta', bg: '--color-ink', ratio: '7,2', use: 'Hervorhebung auf Dunkel' },
  { fg: '--color-error', bg: '--color-white', ratio: '6,2', use: 'Fehlermeldungen' },
  { fg: '--color-placeholder', bg: '--color-white', ratio: '5,7', use: 'Platzhalter in Feldern' },
]

// Pairs that fail AA as text: listed so nobody reintroduces them
const contrastFails = [
  { fg: '--color-sage', bg: '--color-cream', ratio: '4,1' },
  { fg: '--color-sage', bg: '--color-ink', ratio: '3,4' },
  { fg: '--color-grey', bg: '--color-white', ratio: '3,1' },
  { fg: '--color-terracotta', bg: '--color-white', ratio: '2,2' },
  { fg: '--color-blue', bg: '--color-ink', ratio: '2,7' },
]

const typeScale = [
  { token: '--text-2xl', label: 'Seitentitel', heading: true },
  { token: '--text-xl', label: 'Abschnittstitel', heading: true },
  { token: '--text-lg', label: 'Kartentitel', heading: true },
  { token: '--text-md', label: 'Fließtext', heading: false },
  { token: '--text-sm', label: 'Kleintext, Labels, Feldhinweise', heading: false },
  { token: '--text-xs', label: 'Eyebrow, Card-Tags (13 px, Untergrenze)', heading: false },
]

const spacing = [
  { token: '--space-xs', use: 'Innerhalb kleiner Elemente: Label zu Feld' },
  { token: '--space-sm', use: 'Zwischen zusammengehörigen Elementen' },
  { token: '--space-md', use: 'Zwischen Blöcken in einer Karte oder einem Formular' },
  { token: '--space-lg', use: 'Zwischen Gruppen, kleine Abschnitte' },
  { token: '--space-xl', use: 'Abschnitte, Bild zu Text' },
]

// The agreed icon set: pick new icons on lucide.dev and add them here first
const iconSet = [
  { icon: ArrowRight, name: 'ArrowRight', use: 'Weiter (nur in Texten, nicht an Buttons oder Karten)' },
  { icon: ArrowLeft, name: 'ArrowLeft', use: 'Zurück' },
  { icon: ChevronDown, name: 'ChevronDown', use: 'Mehr zeigen (BaseExpandButton), dreht sich beim Aufklappen' },
  { icon: ChevronLeft, name: 'ChevronLeft', use: 'Slider: vorheriges Bild' },
  { icon: ChevronRight, name: 'ChevronRight', use: 'Slider: nächstes Bild' },
  { icon: ArrowUpRight, name: 'ArrowUpRight', use: 'Externer Link' },
  { icon: X, name: 'X', use: 'Schließen; falsche Antwort im Quiz' },
  { icon: Menu, name: 'Menu', use: 'Menü (mobil)' },
  { icon: Search, name: 'Search', use: 'Suche' },
  { icon: Check, name: 'Check', use: 'Erledigt, Auswahl; richtige Antwort im Quiz' },
  { icon: Info, name: 'Info', use: 'Hinweis' },
  { icon: Cookie, name: 'Cookie', use: 'Cookie-Einstellungen (Footer)' },
  { icon: CircleAlert, name: 'CircleAlert', use: 'Fehlermeldung (BaseNotice)' },
  { icon: Mail, name: 'Mail', use: 'E-Mail, Kontakt' },
  { icon: Phone, name: 'Phone', use: 'Telefon' },
  { icon: MapPin, name: 'MapPin', use: 'Ort, Anfahrt' },
  { icon: MapIcon, name: 'Map', use: 'Platzhalter, solange die Karte nicht geladen ist' },
  { icon: Clock, name: 'Clock', use: 'Uhrzeit' },
  { icon: CalendarDays, name: 'CalendarDays', use: 'Datum, Termine' },
  { icon: Images, name: 'Images', use: 'Archiv, Galerie' },
  { icon: Printer, name: 'Printer', use: 'Print (3D-Druck)' },
  { icon: Hammer, name: 'Hammer', use: 'Handwerk' },
  { icon: Croissant, name: 'Croissant', use: 'Bite (Snacks)' },
  { icon: Sun, name: 'Sun', use: 'Heller Modus' },
  { icon: MoonStar, name: 'MoonStar', use: 'Dunkler Modus' },
  { icon: LayoutDashboard, name: 'LayoutDashboard', use: 'Admin: Übersicht' },
  { icon: Package, name: 'Package', use: 'Admin: Produkte; Produktkarte ohne Foto (andere Kategorien); untere Navigation: Produkte' },
  { icon: Inbox, name: 'Inbox', use: 'Admin: Kontaktanfragen' },
  { icon: Settings, name: 'Settings', use: 'Admin: Einstellungen' },
  { icon: Users, name: 'Users', use: 'Admin: Benutzer; Startseite: eine Klasse (Team); untere Navigation: Über uns' },
  { icon: House, name: 'House', use: 'Untere Navigation (Handy): Startseite' },
  { icon: Store, name: 'Store', use: 'Startseite: ein Unternehmen (Verkauf)' },
  { icon: Lightbulb, name: 'Lightbulb', use: 'Startseite: viele Ideen' },
  { icon: KeyRound, name: 'KeyRound', use: 'Admin: Passwort ändern' },
  { icon: LogOut, name: 'LogOut', use: 'Admin: Abmelden' },
  { icon: UserPlus, name: 'UserPlus', use: 'Admin: Benutzer anlegen' },
  { icon: Pencil, name: 'Pencil', use: 'Admin: Bearbeiten' },
  { icon: Plus, name: 'Plus', use: 'Admin: Produkt oder Kategorie anlegen' },
  { icon: ImagePlus, name: 'ImagePlus', use: 'Admin: Bilder hochladen' },
  { icon: Trash2, name: 'Trash2', use: 'Admin: Löschen' },
  { icon: ArrowUp, name: 'ArrowUp', use: 'Admin: in der Reihenfolge nach vorne' },
  { icon: ArrowDown, name: 'ArrowDown', use: 'Admin: in der Reihenfolge nach hinten' },
  { icon: Copy, name: 'Copy', use: 'Kopieren' },
]

const logoAlt = 'PRINT&BITE – ein Schülerunternehmen der BBS I Lüneburg'

// Slider demo: the one sample photo three times (the styleguide keeps a single committed photo)
const sliderSamples = [1, 2, 3].map((n) => ({
  src: samplePhoto,
  alt: `Holzprodukte der Schülerfirma, Beispielbild ${n}`,
}))

/** Demo state for BaseLightbox: opened from the zoomable slider at the clicked image */
const lightboxOpen = ref(false)
const lightboxStart = ref(0)

/** Polaroid demo: sample events; the card opens its photos and the full text in the lightbox */
interface PolaroidEvent {
  title: string
  date: string
  location: string
  description?: string
  photos: number
}

const polaroidEvents: PolaroidEvent[] = [
  {
    title: 'Wirtschaft-Live-Messe',
    date: '2026-03-12',
    location: 'BBS I Lüneburg',
    description:
      'Zwei Tage Messe in der BBS I: Wir haben unsere 3D-Druck-Produkte gezeigt, Fragen zum Recycling beantwortet und die ersten Schlüsselanhänger live gedruckt. Am zweiten Tag kamen viele Klassen aus anderen Schulen vorbei, und am Ende war unser Filament fast aufgebraucht.',
    photos: 1,
  },
  {
    title: 'Summer-Sale',
    date: '2026-06-10',
    location: 'Schulhof BBS I',
    description: 'Verkauf auf dem Schulhof mit Snacks aus der Bite-Ecke.',
    photos: 2,
  },
  {
    title: 'Tag der offenen Tür',
    date: '2026-03-03',
    location: 'BBS I Lüneburg',
    description:
      'Viele Besucherinnen und Besucher, ein volles Kuchenbuffet und am Ende waren fast alle Holzfiguren verkauft. Danke an alle, die vorbeigeschaut haben, und an die BBS II für die Zusammenarbeit beim Handwerk.',
    photos: 6,
  },
  {
    title: 'Noch ohne Fotos',
    date: '2026-04-24',
    location: 'Marktplatz Lüneburg',
    description: 'Unser Stand auf dem Wochenmarkt. Die Fotos folgen bald.',
    photos: 0,
  },
]

const polaroidOpen = ref(false)
const polaroidEvent = ref<PolaroidEvent | null>(null)
/** The one sample photo, once per photo of the event */
const polaroidImages = computed(() =>
  Array.from({ length: polaroidEvent.value?.photos ?? 0 }, (_, n) => ({
    src: samplePhoto,
    alt: `${polaroidEvent.value?.title}, Foto ${n + 1}`,
  })),
)

function openPolaroid(event: PolaroidEvent) {
  polaroidEvent.value = event
  polaroidOpen.value = true
}

function openLightbox(index: number) {
  lightboxStart.value = index
  lightboxOpen.value = true
}

/** Demo state for BaseExpandButton */
const expandDemo = ref(false)

const logoVariants = [
  {
    name: 'Schriftzug',
    file: 'logo-text',
    dark: logoTextDark,
    light: logoTextLight,
    use: 'Standard: Header, Footer, schmale Querformate.',
    minimum: 'mind. 160 px breit',
  },
  {
    name: 'Bildmarke',
    file: 'logo-mark',
    dark: logoMarkDark,
    light: logoMarkLight,
    use: 'Nur wo der Name schon daneben steht oder bekannt ist: Hero, Favicon, Stempel.',
    minimum: 'mind. 40 px hoch',
  },
  {
    name: 'Komplett',
    file: 'logo-full',
    dark: logoFullDark,
    light: logoFullLight,
    use: 'Große Markenmomente: Über-uns, Druck, Social Media, Messe.',
    minimum: 'mind. 200 px breit',
  },
]

// Mobile first: no query is the phone, each breakpoint only adds (min-width)
const breakpoints = [
  { value: '–', px: '0–767 px', name: 'Basis (Handy)', use: 'Eine Spalte, alles gestapelt. Ohne Media Query.' },
  { value: '48rem', px: 'ab 768 px', name: 'Tablet', use: 'Zwei Spalten (Media + Text, Footer), größeres Logo.' },
  { value: '64rem', px: 'ab 1024 px', name: 'Desktop', use: 'Header in einer Zeile, breite Raster, Footer in einer Zeile.' },
]

const radii = [
  { token: '--radius-sm', label: 'Felder, Sticker' },
  { token: '--radius-md', label: 'Bilder' },
  { token: '--radius-organic', label: 'Karten, Modals, Fotos neben Text' },
  { token: '--radius-pill', label: 'Buttons, Bildunterschriften' },
]

// Sample data for the info blocks (fixed dates, so the demo never runs empty)
const featureItems: FeatureItem[] = [
  { icon: Printer, title: 'Print', text: 'Schlüsselanhänger aus dem 3D-Drucker.', href: '#infobausteine', linkLabel: 'Mehr zu Print' },
  { icon: Hammer, title: 'Handwerk', text: 'Holzprodukte aus der BBS\u00a0II.', href: '#infobausteine', linkLabel: 'Mehr zum Handwerk' },
  { icon: Croissant, title: 'Bite', text: 'Pizzaschnecken und Brezeln.' },
]

const sampleEvents = [
  {
    id: 1,
    name: 'Wirtschaft-Live-Messe',
    description: null,
    location: 'BBS I Lüneburg',
    startDate: '2027-03-14',
    startTime: '10:00',
    endTime: '15:00',
  },
  { id: 2, name: 'Summer-Sale', description: null, location: 'Pausenhalle', startDate: '2027-06-18', startTime: '09:00', endTime: null },
]

const topics = [
  { value: 'products', label: 'Frage zu Produkten' },
  { value: 'event', label: 'Termin oder Verkaufsstand' },
  { value: 'other', label: 'Etwas anderes' },
]

const form = reactive({ name: '', email: 'keine-mail', topic: '', message: '', consent: false })

// Table demo: sample rows like the user management
const tableColumns: TableColumn[] = [
  { key: 'name', label: 'Name' },
  { key: 'role', label: 'Rolle' },
  { key: 'status', label: 'Status' },
  { key: 'actions', label: 'Aktionen', hideLabel: true, align: 'end' },
]
const tableRows = [
  { id: 1, name: 'lena', role: 'Admin', status: 'Aktiv' },
  { id: 2, name: 'max', role: 'User', status: 'Muss Passwort ändern' },
  { id: 3, name: 'tom', role: 'User', status: 'Deaktiviert' },
]
const modalOpen = ref(false)
const smallModalOpen = ref(false)
const fullModalOpen = ref(false)
const submitting = ref(false)

function fakeSubmit() {
  submitting.value = true
  setTimeout(() => (submitting.value = false), 1500)
}
</script>

<template>
  <main class="styleguide">
    <!-- Intro -->
    <BaseSection as="header" tone="cream">
      <div class="intro">
        <BaseHeading
          :level="1"
          eyebrow="Nur im Dev-Server"
          title="Styleguide"
          highlight="Print & Bite."
        >
          <p>
            Alle festen Stilregeln an einem Ort. Neue Seiten werden nur aus diesen Bausteinen und den
            Design-Tokens (<code>src/assets/css/tokens.css</code>) gebaut, keine eigenen Farben,
            Abstände oder Schriftgrößen.
          </p>
          <p>
            <strong>Regeln sind ein Werkzeug, kein Selbstzweck.</strong> Sie gelten als Standard und sollen genutzt
            werden. Sieht etwas mit ihnen nicht gut aus, darf und soll man sie bewusst brechen. Dann kurz im Code
            kommentieren, warum, und wenn es öfter vorkommt, die Regel hier anpassen.
          </p>
        </BaseHeading>

        <div class="intro__art">
          <BaseImage
            :src="samplePhoto"
            alt="Holzprodukte der Schülerfirma"
            frame="blob"
            ratio="1 / 1"
            class="intro__image"
          />
          <BaseDecor kind="swirl" class="intro__rays" />
          <BaseDecor kind="salt" color="blue" class="intro__dots" />
          <BaseSticker class="intro__sticker">Mit Ideen gemacht!</BaseSticker>
        </div>
      </div>
    </BaseSection>

    <!-- Logo -->
    <BaseSection tone="light" spacing="md">
      <BaseHeading eyebrow="Marke" title="Logo" :level="2">
        <p>
          Drei Versionen, jede in Dunkel (auf hellen Flächen) und Hell (auf dunklen Flächen). Die Dateien
          liegen als SVG in <code>src/assets/brand/</code> und sind in jeder Größe scharf. Das Logo wird
          immer als Bild eingebunden, nie als Text nachgebaut und nie verändert.
        </p>
      </BaseHeading>

      <div class="logo-grid">
        <article v-for="logo in logoVariants" :key="logo.file" class="logo-card">
          <div class="logo-card__stage logo-card__stage--light">
            <img :src="logo.dark" :alt="logoAlt" class="logo-card__img" />
          </div>
          <div class="logo-card__stage logo-card__stage--dark">
            <img :src="logo.light" :alt="logoAlt" class="logo-card__img" />
          </div>
          <h3 class="logo-card__name">{{ logo.name }}</h3>
          <p><code>{{ logo.file }}-dark.svg</code> / <code>{{ logo.file }}-light.svg</code></p>
          <p>{{ logo.use }}</p>
          <p class="note">{{ logo.minimum }}</p>
        </article>
      </div>

      <h3 class="sub-title">Regeln</h3>
      <ul class="rule-list">
        <li>
          <strong>Immer die SVG-Logos:</strong> nur die sechs Dateien
          <code>logo-{text,mark,full}-{dark,light}.svg</code> aus <code>src/assets/brand/</code>, per
          <code>import</code> eingebunden. Keine PNG/JPG-Versionen, keine Screenshots oder alten Dateien aus
          <code>public/images/</code>. Nur SVG ist in jeder Größe scharf.
        </li>
        <li>
          <strong>Farbe nach Hintergrund:</strong> <code>-dark</code> auf Weiß und Creme,
          <code>-light</code> auf Dunkelblau und Blau. Andere Farben oder CSS-Filter sind tabu.
        </li>
        <li>
          <strong>Schutzzone:</strong> rundum frei mindestens die halbe Höhe des Schriftzugs
          „PRINT&amp;BITE“. Keine Texte, Sticker oder Deko in diesem Bereich.
        </li>
        <li>
          <strong>Ruhig und gerade:</strong> Das Logo ist der feste Anker der Seite. Keine Drehung, kein
          Rahmen (<code>BaseFrame</code>), kein Sticker darüber, keine Schatten. Verspielt sind nur die
          Elemente drumherum.
        </li>
        <li>
          <strong>Proportionen:</strong> nur über Breite <em>oder</em> Höhe skalieren, nie beides fest
          setzen. Nicht beschneiden.
        </li>
        <li>
          <strong>Einmal pro Ansicht groß:</strong> Header und Footer zeigen den Schriftzug; darüber
          hinaus höchstens eine große Logo-Platzierung pro Seite.
        </li>
        <li>
          <strong>Barrierefreiheit:</strong> <code>alt="{{ logoAlt }}"</code>. Ist das Logo ein Link zur
          Startseite, beschreibt der Alt-Text das Ziel („PRINT&amp;BITE – Startseite“).
        </li>
      </ul>

      <h3 class="sub-title">Schutzzone</h3>
      <div class="logo-clearspace">
        <img :src="logoTextDark" :alt="logoAlt" class="logo-clearspace__img" />
      </div>

      <h3 class="sub-title">Nicht so</h3>
      <div class="logo-donts">
        <figure class="logo-dont logo-dont--stretch">
          <div class="logo-dont__stage"><img :src="logoTextDark" alt="" class="logo-dont__img" /></div>
          <figcaption><BaseIcon :icon="X" size="sm" class="logo-dont__x" /> Nicht verzerren</figcaption>
        </figure>
        <figure class="logo-dont logo-dont--rotate">
          <div class="logo-dont__stage"><img :src="logoTextDark" alt="" class="logo-dont__img" /></div>
          <figcaption><BaseIcon :icon="X" size="sm" class="logo-dont__x" /> Nicht drehen</figcaption>
        </figure>
        <figure class="logo-dont logo-dont--shadow">
          <div class="logo-dont__stage"><img :src="logoTextDark" alt="" class="logo-dont__img" /></div>
          <figcaption><BaseIcon :icon="X" size="sm" class="logo-dont__x" /> Keine Effekte oder Schatten</figcaption>
        </figure>
        <figure class="logo-dont logo-dont--photo">
          <div class="logo-dont__stage" :style="{ backgroundImage: `url(${samplePhoto})` }">
            <img :src="logoTextDark" alt="" class="logo-dont__img" />
          </div>
          <figcaption><BaseIcon :icon="X" size="sm" class="logo-dont__x" /> Nicht auf unruhigen Fotos</figcaption>
        </figure>
      </div>

      <h3 class="sub-title">Firmenlogo Vier Gewinnt GmbH</h3>
      <p>
        Logo der IT-Firma, die diese Webseite baut, nicht von PRINT&amp;BITE. Handgezeichnet und als SVG
        nachgezogen: ein Laptop mit vier Steinen in einer Diagonale als „Vier“, daneben „Gewinnt GmbH“.
        Dateien in <code>src/views/dev/images/</code>, nur in dieser Entwicklerseite eingebunden.
      </p>
      <div class="logo-grid">
        <article class="logo-card">
          <div class="logo-card__stage logo-card__stage--light">
            <img :src="teamLogoDark" alt="Vier Gewinnt GmbH" class="logo-card__img" />
          </div>
          <div class="logo-card__stage logo-card__stage--dark">
            <img :src="teamLogoLight" alt="Vier Gewinnt GmbH" class="logo-card__img" />
          </div>
          <p><code>vier-gewinnt-dark.svg</code> / <code>vier-gewinnt-light.svg</code></p>
        </article>
      </div>
    </BaseSection>

    <!-- Colours -->
    <BaseSection tone="light" spacing="md">
      <BaseHeading eyebrow="Tokens" title="Farben" :level="2">
        <p>
          Sieben Farben plus Fehlerrot und ein Platzhaltergrau, mehr nicht. Text ist immer Dunkelblau
          (auf Dunkel weiß); Terrakotta ist die einzige Signalfarbe.
        </p>
      </BaseHeading>
      <ul class="swatches">
        <li v-for="color in colors" :key="color.token" class="swatch">
          <span class="swatch__color" :style="{ background: `var(${color.token})` }"></span>
          <strong>{{ color.name }}</strong>
          <code>{{ color.token }}</code>
          <small>{{ color.use }}</small>
        </li>
      </ul>

      <h3 class="sub-title">Kontraste (WCAG 2.2 AA)</h3>
      <p class="note">
        Normaler Text braucht mindestens 4,5:1, großer Text (ab 24 px, fett ab 18,5 px) und Ränder von
        Bedienelementen 3:1. Nur diese Paare für Text verwenden:
      </p>
      <table class="contrast-table">
        <thead>
          <tr>
            <th scope="col">Beispiel</th>
            <th scope="col">Text auf Fläche</th>
            <th scope="col">Kontrast</th>
            <th scope="col">Einsatz</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="pair in contrastPairs" :key="pair.fg + pair.bg">
            <td>
              <span class="contrast-sample" :style="{ color: `var(${pair.fg})`, background: `var(${pair.bg})` }">
                Aa
              </span>
            </td>
            <td><code>{{ pair.fg }}</code> auf <code>{{ pair.bg }}</code></td>
            <td>{{ pair.ratio }}:1</td>
            <td>{{ pair.use }}</td>
          </tr>
        </tbody>
      </table>

      <h3 class="sub-title">Nicht für Text</h3>
      <ul class="contrast-fails">
        <li v-for="pair in contrastFails" :key="pair.fg + pair.bg">
          <span class="contrast-sample" :style="{ color: `var(${pair.fg})`, background: `var(${pair.bg})` }">
            Aa
          </span>
          <code>{{ pair.fg }}</code> auf <code>{{ pair.bg }}</code>: {{ pair.ratio }}:1
        </li>
      </ul>

      <h3 class="sub-title">Regeln</h3>
      <ul class="rule-list">
        <li>
          <strong>Salbei, Grau und Terrakotta sind keine Textfarben.</strong> Salbei bleibt Deko (Blobs,
          Platten), Grau ist für Linien und Feldränder (3,1:1 reicht dort), Terrakotta
          als Text nur auf Dunkel. Eyebrows und Card-Tags sind deshalb Dunkelblau, auf Dunkel weiß.
        </li>
        <li>
          <strong>Platzhalter</strong> nutzen <code>--color-placeholder</code> und ersetzen nie ein Label:
          sie verschwinden beim Tippen.
        </li>
        <li>
          <strong>Neue Paare</strong> erst messen (z. B. WebAIM Contrast Checker) und dann hier in die Tabelle
          eintragen.
        </li>
        <li>
          <strong>Fokus:</strong> Jedes Bedienelement zeigt bei Tastaturbedienung den Ring aus
          <code>--focus-ring</code> (weiß + blau, auf jedem Untergrund sichtbar). Dazu kommt eine
          transparente Outline, die der Windows-Kontrastmodus sichtbar macht, weil er Schatten entfernt.
          Nie <code>outline: none</code> ohne Ersatz setzen.
        </li>
      </ul>
    </BaseSection>

    <!-- Typography -->
    <BaseSection tone="cream" spacing="md">
      <BaseHeading eyebrow="Tokens" title="Typografie" :level="2">
        <p>
          Überschriften wie im Hero der Startseite: kräftige Serifenschrift mit leicht engem
          Zeichenabstand (<code>--font-display</code>, Georgia, später Best Swashed). Text und UI:
          <code>--font-body</code> (Trebuchet MS wie in Header und Footer, später Archibrazo).
        </p>
      </BaseHeading>
      <ul class="type-scale">
        <li v-for="step in typeScale" :key="step.token" class="type-scale__row">
          <code>{{ step.token }}</code>
          <span :class="{ 'is-display': step.heading }" :style="{ fontSize: `var(${step.token})` }">
            {{ step.label }}
          </span>
        </li>
      </ul>

      <h3 class="sub-title">Regeln</h3>
      <ul class="rule-list">
        <li>
          <strong>Mindestgröße 13 px</strong> (<code>--text-xs</code>), und das nur für fette
          Großbuchstaben-Labels, Tags und Footer-Kleingedrucktes. Lesetext wie Feldhinweise ist mindestens
          <code>--text-sm</code> (14 px), Fließtext <code>--text-md</code> (16 px).
        </li>
        <li>
          <strong>Gewicht 700</strong> (<code>--weight-heading</code>): Georgia und die Ersatzschriften haben
          keinen 800er-Schnitt, der Browser würde die Fettung sonst künstlich und unsauber erzeugen.
        </li>
        <li>
          <strong>Laufweite -0,02em</strong> (<code>--tracking-heading</code>): eng genug für den
          Hero-Look, bleibt mit Ersatzschriften und kleinen Titeln lesbar.
        </li>
        <li>
          <strong>Zeilenabstand 1,15</strong> (<code>--leading-heading</code>): Mehrzeilige Überschriften
          bleiben kompakt, die Zeilen berühren sich aber nicht.
        </li>
        <li>
          Gewicht, Laufweite und Zeilenabstand neu prüfen, sobald Best Swashed lizenziert und eingebunden ist; nur in
          <code>tokens.css</code> ändern.
        </li>
      </ul>
    </BaseSection>

    <!-- Icons -->
    <BaseSection tone="light" spacing="md">
      <BaseHeading eyebrow="Komponente" title="Icons" :level="2">
        <p>
          Alle Icons kommen aus <strong>Lucide</strong> (<code>@lucide/vue</code>) und werden nur über
          <code>BaseIcon</code> eingebunden: feste Größen, 2px-Linie wie unsere Rahmen, Farbe aus dem
          umgebenden Text.
        </p>
      </BaseHeading>

      <h3 class="sub-title">Icon-Satz</h3>
      <ul class="icon-grid">
        <li v-for="item in iconSet" :key="item.name" class="icon-tile">
          <BaseIcon :icon="item.icon" size="lg" />
          <code>{{ item.name }}</code>
          <small>{{ item.use }}</small>
        </li>
      </ul>

      <h3 class="sub-title">Größen</h3>
      <div class="demo-row">
        <span class="icon-size"><BaseIcon :icon="Mail" size="sm" /> <code>sm</code> 16 px, in kleinem Text</span>
        <span class="icon-size"><BaseIcon :icon="Mail" /> <code>md</code> 20 px, Standard</span>
        <span class="icon-size"><BaseIcon :icon="Mail" size="lg" /> <code>lg</code> 24 px, alleinstehend</span>
        <span class="icon-size"><BaseIcon :icon="Mail" size="xl" /> <code>xl</code> 48 px, ein großes Deko-Icon (z. B. am Modal-Titel); Linie wächst mit (4 px), sonst wirkt es zu dünn</span>
      </div>

      <h3 class="sub-title">Im Einsatz</h3>
      <div class="demo-row">
        <span class="icon-inline"><BaseIcon :icon="CalendarDays" size="sm" /> 14.03.2027</span>
        <span class="icon-inline"><BaseIcon :icon="Clock" size="sm" /> 14:00 Uhr</span>
        <span class="icon-inline"><BaseIcon :icon="MapPin" size="sm" /> BBS I Lüneburg</span>
        <span class="icon-inline icon-inline--blue"><BaseIcon :icon="Info" /> Hinweis in Blau</span>
        <button type="button" class="icon-button">
          <BaseIcon :icon="X" label="Schließen" />
        </button>
        <span class="note">Schließen-Button ohne Text, daher mit <code>label</code></span>
      </div>
      <div class="demo-row demo-row--dark">
        <span class="icon-inline"><BaseIcon :icon="MapPin" size="sm" /> Auf Dunkel weiß, wie der Text</span>
        <span class="icon-inline"><BaseIcon :icon="Sun" /> <BaseIcon :icon="MoonStar" size="sm" /> optischer Ausgleich</span>
      </div>

      <h3 class="sub-title">Regeln</h3>
      <ul class="rule-list">
        <li>
          <strong>Nur Lucide über <code>BaseIcon</code>:</strong> keine anderen Icon-Sets, keine
          eigenen SVG-Icons, keine Emojis und keine Unicode-Zeichen (→ ↗ × ✉). Ausnahmen: Schnecke und Salz
          sind Deko (<code>BaseDecor</code>), keine Icons; einzelne Links dürfen unseren
          Kringel-Pfeil tragen (<code>BaseButton curl</code>, Regeln siehe Buttons); andere Buttons und Karten
          haben keinen Pfeil, Slider blättern mit Chevrons.
        </li>
        <li>
          <strong>Fester Satz:</strong> Neue Icons auf <code>lucide.dev</code> aussuchen und zuerst hier
          im Satz ergänzen, damit ein Begriff immer dasselbe Icon hat (z. B. Ort = <code>MapPin</code>).
        </li>
        <li>
          <strong>Größe:</strong> nur <code>sm</code>, <code>md</code>, <code>lg</code>. Linie immer
          2px, nie gefüllt. <em>Optischer Ausgleich:</em> Ein Icon mit wenig Fläche (z. B.
          <code>Sun</code> neben <code>MoonStar</code>) darf eine Stufe größer sein als sein Gegenstück,
          damit beide gleich groß wirken.
        </li>
        <li>
          <strong>Farbe:</strong> kommt aus dem Text (Dunkelblau, auf Dunkel weiß). Blau zur Hervorhebung,
          Terrakotta nur in Call-to-Actions.
        </li>
        <li>
          <strong>Barrierefreiheit:</strong> Icons neben Text sind Deko (automatisch versteckt). Steht ein
          Icon allein (z. B. Schließen-Button), braucht es <code>label</code>.
        </li>
      </ul>
    </BaseSection>

    <!-- Spacing, radii, shadows -->
    <BaseSection tone="light" spacing="md">
      <BaseHeading eyebrow="Tokens" title="Abstände, Formen, Schatten" :level="2">
        <p>Fünf Abstände und ein einziger Schatten. Was nicht passt, bekommt keinen neuen Wert.</p>
      </BaseHeading>
      <div class="tokens-grid">
        <div>
          <h3 class="sub-title">Abstände</h3>
          <ul class="spacing">
            <li v-for="space in spacing" :key="space.token">
              <code>{{ space.token }}</code>
              <span class="spacing__bar" :style="{ width: `var(${space.token})` }"></span>
              <small>{{ space.use }}</small>
            </li>
          </ul>
        </div>
        <div>
          <h3 class="sub-title">Radien</h3>
          <ul class="radii">
            <li v-for="radius in radii" :key="radius.token">
              <span class="radii__box" :style="{ borderRadius: `var(${radius.token})` }"></span>
              <code>{{ radius.token }}</code>
              <small>{{ radius.label }}</small>
            </li>
          </ul>
          <h3 class="sub-title">Schatten (hart, ohne Weichzeichner)</h3>
          <div class="shadows">
            <span class="shadows__box">Standard: Blau</span>
            <span class="shadows__box shadows__box--dark">Auf Dunkel: Terrakotta</span>
          </div>
          <p class="note">
            Ein Versatz für alles (<code>--shadow-offset</code>). Die Farbe kommt aus
            <code>--shadow-color</code>: Blau, auf dunklen oder blauen Flächen Terrakotta.
          </p>
        </div>
      </div>
    </BaseSection>

    <!-- Responsive -->
    <BaseSection tone="cream" spacing="md">
      <BaseHeading eyebrow="Grundlage" title="Mobile First" :level="2">
        <p>
          Jede Komponente und Seite wird zuerst für das Handy gebaut. Größere Bildschirme ergänzen nur
          etwas, sie bauen nichts zurück.
        </p>
      </BaseHeading>

      <h3 class="sub-title">Breakpoints</h3>
      <table class="contrast-table">
        <thead>
          <tr>
            <th scope="col">Wert</th>
            <th scope="col">Breite</th>
            <th scope="col">Stufe</th>
            <th scope="col">Was dazukommt</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="point in breakpoints" :key="point.name">
            <td><code>{{ point.value }}</code></td>
            <td>{{ point.px }}</td>
            <td>{{ point.name }}</td>
            <td>{{ point.use }}</td>
          </tr>
        </tbody>
      </table>

      <h3 class="sub-title">Regeln</h3>
      <ul class="rule-list">
        <li>
          <strong>Nur <code>min-width</code>:</strong> Basis-CSS ohne Query ist die Handy-Ansicht, darüber
          <code>@media (min-width: 48rem)</code> und <code>(min-width: 64rem)</code>. Keine
          <code>max-width</code>-Queries und keine anderen Werte. CSS-Variablen gehen in Queries nicht, die
          Werte stehen deshalb als Konvention in <code>tokens.css</code>.
        </li>
        <li>
          <strong>Komponenten fragen ihren Platz ab, nicht den Bildschirm:</strong>
          <code>@container (min-width: 48rem)</code>, wie bei <code>BaseMediaText</code>. So funktioniert
          eine Komponente auch in einer schmalen Spalte. <code>@media</code> nur für das Seitenlayout
          (Header, Footer).
        </li>
        <li>
          <strong>Raster ohne Query, wo es geht:</strong>
          <code>repeat(auto-fill, minmax(min(16rem, 100%), 1fr))</code> bricht von selbst um und wird nie
          breiter als der Platz.
        </li>
        <li>
          <strong>Fließende Größen:</strong> Titel (<code>--text-xl</code>, <code>--text-2xl</code>), große
          Abstände (<code>--space-lg</code>, <code>--space-xl</code>) und der Seitenrand wachsen per
          <code>clamp()</code> mit. Dafür braucht es keine Breakpoints.
        </li>
        <li>
          <strong>Tippflächen mindestens 44 px</strong> (<code>--tap-min</code>). Kleine Bedienelemente
          (sm-Buttons, Text-Links, Sprach- und Theme-Button, Schließen) behalten ihr Aussehen und bekommen
          die Klasse <code>tap-target</code>: ein unsichtbarer Rand vergrößert die Fläche.
          <em>Ausnahme:</em> Gestapelte Linklisten (Footer) dürfen auf Desktop mit Maus
          (<code>@media (min-width: 64rem) and (pointer: fine)</code>) auf 32 px schrumpfen. Mit Touch
          bleiben sie bei jeder Breite 44 px hoch.
        </li>
        <li>
          <strong>Einblenden nur im Hero:</strong> Die globale Klasse <code>enter</code> (aus
          <code>base.css</code>) blendet Elemente beim Laden einmal von unten ein, <code>enter--delay</code> lässt
          ein zweites folgen. Nie beim Scrollen, nie auf jedem Abschnitt. Bei reduzierter Bewegung entfällt sie.
        </li>
        <li>
          <strong>Hover nur mit Maus:</strong> Jede <code>:hover</code>-Regel steht in
          <code>@media (hover: hover)</code>, sonst bleibt der Zustand auf dem Handy nach dem Tippen hängen.
          Als Rückmeldung beim Tippen dient <code>:active</code> (Primary und Accent drücken sich ein).
        </li>
        <li>
          <strong>Formularfelder mit 16 px Schrift</strong> (<code>--text-md</code>), sonst zoomt iOS beim
          Antippen hinein.
        </li>
        <li>
          <strong>Prüfen bei</strong> 360, 390, 768, 1024 und 1440 px. Bei 320 px darf nichts seitlich
          scrollen (WCAG 1.4.10 Reflow).
        </li>
      </ul>
    </BaseSection>

    <!-- Buttons -->
    <BaseSection tone="cream" spacing="md">
      <BaseHeading eyebrow="Komponente" title="Buttons" :level="2">
        <p>
          <code>BaseButton</code>: ein Button für Aktionen und Links (<code>to</code>, <code>href</code>
          oder <code>&lt;button&gt;</code>). Pro Bereich höchstens ein Primary oder Accent.
        </p>
      </BaseHeading>
      <div class="demo-rows">
        <div class="demo-row">
          <BaseButton variant="primary">Primary</BaseButton>
          <BaseButton variant="accent">Accent</BaseButton>
          <BaseButton variant="secondary">Secondary</BaseButton>
          <BaseButton variant="text" curl>Text-Link</BaseButton>
        </div>
        <div class="demo-row">
          <BaseButton variant="primary" size="sm">Primary sm</BaseButton>
          <BaseButton variant="accent" size="sm">Accent sm</BaseButton>
          <BaseButton variant="secondary" size="sm">Secondary sm</BaseButton>
        </div>
        <div class="demo-row">
          <BaseButton variant="primary" disabled>Deaktiviert</BaseButton>
          <BaseButton variant="primary" loading>Wird gesendet</BaseButton>
          <BaseButton variant="secondary" to="/termine">Als Router-Link</BaseButton>
        </div>
        <div class="demo-row demo-row--dark">
          <BaseButton variant="primary">Primary</BaseButton>
          <BaseButton variant="accent">Accent</BaseButton>
          <BaseButton variant="secondary">Secondary</BaseButton>
          <BaseButton variant="text" curl>Text-Link</BaseButton>
          <span class="note">Auf dunklen Flächen (Header, Footer, <code>tone="dark"</code>)</span>
        </div>
      </div>

      <h3 id="kringelpfeil" class="sub-title">Kringel-Pfeil: BaseButton curl</h3>
      <p class="note">
        Der einzige Pfeil an Buttons, eingeschaltet mit <code>curl</code>: in Ruhe wie eine
        Pizzaschnecke eingerollt. Beim Hover oder Fokus zieht er sich wie ein Maßband lang: Die Schnecke
        bleibt stehen und wird kleiner, die Linie läuft gerade nach rechts heraus, nichts schwingt herum.
        Auf Touch-Geräten passiert das einmal, sobald er ins Bild kommt; bei reduzierter Bewegung springt
        er ohne Animation.
      </p>
      <ul class="rule-list">
        <li>
          <strong>Sparsam:</strong> nur an einem Textlink, der allein steht (z. B. „Mehr über uns“ unter
          einem Text, „Recyclingfabrik Braunschweig“). Stehen zwei Links nebeneinander, bekommt keiner einen
          Pfeil.
        </li>
        <li>
          <strong>Nur ohne Rahmen:</strong> Den Kringel-Pfeil tragen nur Textlinks
          (<code>variant="text"</code>). Buttons mit Rahmen oder Fläche (Primary, Accent, Secondary) haben
          nie einen Pfeil, <code>curl</code> wird dort ignoriert: Der Rahmen zeigt schon, dass man klicken
          kann, und Primary und Accent drücken sich beim Hover ein.
        </li>
        <li>
          <strong>Nie in Header und Footer:</strong> dort haben Buttons und Links keinen Pfeil.
        </li>
        <li>
          <strong>Nie auf Karten und nie in Bilder-Slidern:</strong> Karten haben gar keinen Pfeil,
          <code>BaseSlider</code> blättert mit Chevrons (&lt; &gt;). Ein Kringel ohne Text
          liest sich nicht als „weiter“.
        </li>
        <li>
          <strong>Bewusste Ausnahme</strong> von „nur Lucide-Icons“: der einzige eigene, animierte Pfeil.
        </li>
      </ul>
      <div class="demo-rows">
        <div class="demo-row">
          <BaseButton variant="text" curl>Recyclingfabrik Braunschweig</BaseButton>
          <BaseButton variant="secondary" curl>Secondary: kein Pfeil</BaseButton>
          <BaseButton variant="primary" curl>Primary: kein Pfeil</BaseButton>
        </div>
        <div class="demo-row demo-row--dark">
          <BaseButton variant="text" curl>Mehr erfahren</BaseButton>
          <BaseButton variant="secondary" curl>Secondary: kein Pfeil</BaseButton>
        </div>
      </div>
    </BaseSection>

    <!-- Forms -->
    <BaseSection tone="light" spacing="md">
      <BaseMediaText>
        <template #media>
          <BaseHeading eyebrow="Komponente" title="Formulare" :level="2">
            <p>
              <code>BaseField</code> liefert Label, Hinweis und Fehler und verknüpft sie automatisch mit
              <code>BaseInput</code>, <code>BaseTextarea</code> oder <code>BaseSelect</code>.
              <code>BaseCheckbox</code> für Einwilligungen, mit <code>error</code> für eine Meldung wie bei
              <code>BaseField</code>.
            </p>
            <p>
              <code>BaseNotice</code> ist die Meldung für ein ganzes Formular (z. B. „Anmeldung zurzeit nicht
              möglich“), <code>tone</code> info oder error. Fehler an einem einzelnen Feld gehören in
              <code>BaseField error</code>.
            </p>
          </BaseHeading>
        </template>

        <form class="demo-form" @submit.prevent="fakeSubmit">
          <div class="demo-form__row">
            <BaseField label="Name" required>
              <BaseInput v-model="form.name" placeholder="Vor- und Nachname" autocomplete="name" />
            </BaseField>
            <BaseField label="E-Mail" required error="Bitte gib eine gültige E-Mail-Adresse ein.">
              <BaseInput v-model="form.email" type="email" />
            </BaseField>
          </div>
          <BaseField label="Thema" hint="Hilft uns, deine Nachricht schneller zu beantworten.">
            <BaseSelect v-model="form.topic" :options="topics" placeholder="Bitte wählen" />
          </BaseField>
          <BaseField label="Nachricht" required>
            <BaseTextarea v-model="form.message" placeholder="Schreib uns deine Nachricht …" />
          </BaseField>
          <BaseCheckbox v-model="form.consent" required>
            Ich bin einverstanden, dass meine Angaben zur Beantwortung meiner Anfrage gespeichert werden.
          </BaseCheckbox>
          <BaseNotice>Passwort geändert. Bitte melde dich mit dem neuen Passwort an.</BaseNotice>
          <BaseNotice tone="error">Anmeldung zurzeit nicht möglich. Bitte später erneut versuchen.</BaseNotice>
          <BaseButton type="submit" variant="primary" :loading="submitting" class="demo-form__submit">
            Absenden
          </BaseButton>
        </form>
      </BaseMediaText>
    </BaseSection>

    <!-- Table -->
    <BaseSection tone="light" spacing="md">
      <BaseHeading eyebrow="Komponente" title="Tabelle" :level="2">
        <p>
          <code>BaseTable</code> für Listen im Admin-Bereich: <code>columns</code> (key, label,
          <code>hideLabel</code>, <code>align</code>), <code>rows</code>, <code>rowKey</code> und eine
          unsichtbare <code>caption</code>. Zellen über den Slot <code>cell-&lt;key&gt;</code>, sonst der Wert
          als Text. Ab 48rem eigener Breite eine echte Tabelle, schmaler wird jede Zeile eine Karte mit
          Beschriftung vor jedem Wert. Ohne Zeilen erscheint der Slot <code>empty</code>.
        </p>
      </BaseHeading>
      <BaseTable
        :columns="tableColumns"
        :rows="tableRows"
        :row-key="(row) => row.id"
        caption="Beispiel: Benutzer mit Rolle und Status"
      >
        <template #cell-name="{ row }"><strong>{{ row.name }}</strong></template>
        <template #cell-actions>
          <BaseButton variant="secondary" size="sm">
            <BaseIcon :icon="Pencil" size="sm" />
            Bearbeiten
          </BaseButton>
        </template>
      </BaseTable>
    </BaseSection>

    <!-- Modal -->
    <BaseSection tone="cream" spacing="md">
      <BaseHeading eyebrow="Komponente" title="Modal" :level="2">
        <p>
          <code>BaseModal</code> mit <code>v-model:open</code>. Esc, Klick auf den Hintergrund und der
          Schließen-Button beenden es; der Fokus bleibt im Dialog. Mit <code>persistent</code> schließen
          nur der Schließen-Button und eigene Aktionen, z. B. solange ein einmaliges Passwort angezeigt wird.
          <code>size</code>: sm (kurze Bestätigungen), md (Standard), lg (Formulare mit mehreren Aktionen), full (ganzer Bildschirm auf Creme, Inhalt in der Seitenbreite; für seitengroße Inhalte, die an Ort und Stelle öffnen, z. B. das Wasserspiel-Quiz auf der Startseite).
          <code>icon</code> setzt ein großes Icon (48 px, Dunkelblau) vor den Titel; der Slot <code>icon</code> ersetzt es, z. B. für den Cookie in Terrakotta im Cookie-Dialog.
        </p>
      </BaseHeading>
      <div class="demo-rows">
        <div class="demo-row">
          <BaseButton variant="primary" @click="modalOpen = true">Modal öffnen</BaseButton>
          <BaseButton variant="secondary" @click="smallModalOpen = true">Kleines Modal</BaseButton>
          <BaseButton variant="secondary" @click="fullModalOpen = true">Vollbild-Modal</BaseButton>
        </div>
      </div>

      <BaseModal v-model:open="modalOpen" eyebrow="Quiz" title="Wie viel Plastik landet im Meer?">
        <p>
          Beispielinhalt: Ein Modal eignet sich für kurze, abgeschlossene Inhalte wie eine Quizfrage,
          eine Bildvergrößerung oder eine Bestätigung.
        </p>
        <template #actions>
          <BaseButton variant="secondary" size="sm" @click="modalOpen = false">Abbrechen</BaseButton>
          <BaseButton variant="primary" size="sm" @click="modalOpen = false">Weiter</BaseButton>
        </template>
      </BaseModal>

      <BaseModal v-model:open="fullModalOpen" size="full" eyebrow="Wissen entdecken" title="Vollbild-Modal">
        <p>Beispielinhalt: Der Dialog füllt den ganzen Bildschirm, der Inhalt bleibt in der Seitenbreite.</p>
      </BaseModal>

      <BaseModal v-model:open="smallModalOpen" size="sm" title="Nachricht gesendet" :icon="Check">
        <p>Danke! Wir melden uns bald bei dir.</p>
        <template #actions>
          <BaseButton variant="accent" size="sm" @click="smallModalOpen = false">Alles klar</BaseButton>
        </template>
      </BaseModal>
    </BaseSection>

    <!-- Image and text blocks -->
    <BaseSection tone="light" spacing="md">
      <BaseHeading eyebrow="Komponenten" title="Bild- und Textblöcke" :level="2">
        <p>
          <code>BaseSection</code> (Hintergrund und Container), <code>BaseHeading</code>,
          <code>BaseMediaText</code>, <code>BaseCard</code> und <code>BaseImage</code>. Kurze
          Hinweise wie „Neu“ oder „Kooperation“ sind ein <code>BaseSticker</code>, keine eigene Pill.
        </p>
      </BaseHeading>

      <h3 class="sub-title">So nutzen wir Bilder</h3>
      <ul class="rule-list">
        <li>
          <strong>Hero:</strong> ein großes Foto in Blob-Form (<code>BaseImage frame="blob"</code>) oder
          für Collagen der runde <code>BaseFrame</code>. Keine Bogen- oder Fensterformen.
        </li>
        <li>
          <strong>Media + Text:</strong> Foto in Blob-Form oder mit organischen Ecken
          (<code>frame="organic"</code>), füllt seine Spalte und sitzt bündig an der Inhaltskante.
        </li>
        <li>
          <strong>Karten:</strong> Foto randlos oben in der Karte; ohne Foto die Prop <code>icon</code>.
        </li>
        <li>
          <strong>Nie</strong> ein Blob-Foto auf einen <code>BaseBlob</code> legen und nie zwei Rahmenformen
          mischen.
        </li>
      </ul>

      <h3 class="sub-title">Blob-Foto: BaseImage frame="blob" (Hero, Media + Text)</h3>
      <div class="image-frames">
        <BaseImage :src="samplePhoto" alt="Holzprodukte der Schülerfirma" frame="blob" ratio="1 / 1" />
        <BaseImage :src="samplePhoto" alt="Holzprodukte der Schülerfirma" frame="blob" :blob-shape="2" ratio="1 / 1" />
      </div>

      <h3 class="sub-title">Verspielter Rahmen: BaseFrame (nur Hero-Collagen)</h3>
      <p class="note">
        Rundes Foto im weißen Passepartout, gegenläufig gedrehte Blob-Platte dahinter, leicht schräg,
        optional ein Label. Platte nur in Kernfarben. Liegen zwei Rahmen nebeneinander, abwechselnd
        <code>tilt</code> left/right. Nie in Karten, Galerien oder Media + Text. Ohne
        <code>src</code> zeigt der Rahmen einen weißen Kreis als Platzhalter (letztes Beispiel). Das
        <code>label</code> ist ein <code>BaseSticker</code> (<code>labelTone</code> terracotta, blue, cream);
        <code>label-position="raised"</code> setzt ihn höher und weiter nach außen, für einen großen
        einzelnen Rahmen.
      </p>
      <div class="frame-grid">
        <BaseFrame :src="samplePhoto" alt="Holzprodukte der Schülerfirma" plate="blue" label="Print" label-tone="terracotta" />
        <BaseFrame :src="samplePhoto" alt="Holzprodukte der Schülerfirma" plate="terracotta" tilt="right" label="Handwerk" />
        <BaseFrame :src="samplePhoto" alt="Holzprodukte der Schülerfirma" plate="ink" label="Team" />
        <BaseFrame :src="samplePhoto" alt="Holzprodukte der Schülerfirma" plate="sage" tilt="right" />
        <BaseFrame alt="Platzhalter, Foto folgt" plate="terracotta" label="Raised" label-tone="blue" label-position="raised" />
      </div>

      <h3 class="sub-title">Ruhige Bilder: BaseImage offset, organic, plain (Media + Text, Galerien, Listen)</h3>
      <div class="image-frames">
        <BaseImage :src="samplePhoto" alt="Holzprodukte der Schülerfirma" frame="offset" ratio="1 / 1" />
        <BaseImage :src="samplePhoto" alt="Holzprodukte der Schülerfirma" frame="offset" ratio="1 / 1" />
        <BaseImage :src="samplePhoto" alt="Holzprodukte der Schülerfirma" frame="organic" ratio="1 / 1">
          <template #caption>3D-Druck</template>
        </BaseImage>
        <BaseImage alt="Platzhalter für ein Produktfoto" frame="plain" ratio="1 / 1" />
      </div>

      <h3 class="sub-title">Bilder-Slider: BaseSlider (Media + Text)</h3>
      <p class="note">
        Mehrere Bilder an einer Stelle, eins sichtbar. Runde Pfeile links und rechts, am ersten und
        letzten Bild geht es wieder von vorne los (endlos wie die Lightbox, kurzes Zurückscrollen); auf dem
        Handy wischt man einfach. Rahmen nur <code>organic</code> (Standard) oder
        <code>plain</code>, alle Bilder im gleichen Seitenverhältnis. Jedes Bild braucht einen eigenen
        Alt-Text, der Slider ein <code>label</code>. Mit <code>zoomable</code> ist jedes Bild ein Knopf
        („Bild vergrößern“), der <code>open</code> mit seinem Index meldet, z. B. für die
        <code>BaseLightbox</code>.
      </p>
      <div class="slider-demo">
        <BaseSlider :images="sliderSamples" label="Beispiel-Slider" ratio="4 / 3" zoomable @open="openLightbox" />
      </div>

      <h3 class="sub-title">Bilder groß: BaseLightbox</h3>
      <p class="note">
        Klick auf ein Bild im Slider oben. Ganze Fotos groß auf einer dunklen Fläche über der ganzen Seite,
        nie beschnitten; runde Pfeile links und rechts, × oben rechts, darunter Titel und „Bild x von y“.
        Blättert mit Pfeiltasten und Wischen, am Ende geht es von vorne los. Esc, × oder ein Klick neben das
        Foto schließen. Für Fotos zum Anschauen (Produkte, Archiv), nicht für Formulare: dafür gibt es
        <code>BaseModal</code>.
      </p>
      <BaseLightbox v-model:open="lightboxOpen" :images="sliderSamples" title="Holzprodukte" :start="lightboxStart" />

      <h3 class="sub-title">Mehr zeigen: BaseExpandButton</h3>
      <p class="note">
        Runder Chevron-Knopf im Look der Slider-Pfeile, mittig unter einer gekürzten Liste (z. B. Produkte:
        zwei Reihen sichtbar). Nur Icon, deshalb immer ein <code>label</code> für Screenreader („Alle 8
        Produkte zeigen“) und <code>controls</code> mit der id der Liste. Aufgeklappt zeigt der Chevron
        nach oben.
      </p>
      <div class="demo-row">
        <BaseExpandButton v-model:expanded="expandDemo" :label="expandDemo ? 'Weniger zeigen' : 'Mehr zeigen'" controls="expand-demo" />
        <p id="expand-demo">{{ expandDemo ? 'Aufgeklappt' : 'Zugeklappt' }}</p>
      </div>
    </BaseSection>

    <BaseSection tone="cream">
      <BaseMediaText>
        <template #media>
          <div class="blob-stage">
            <BaseImage :src="samplePhoto" alt="Holzprodukte der Schülerfirma" frame="blob" ratio="1 / 1" class="blob-stage__image" />
            <BaseSticker tilt="right" class="blob-stage__sticker">Frisch gedruckt</BaseSticker>
          </div>
        </template>

        <BaseHeading eyebrow="Media + Text" title="Nachhaltige Ideen" highlight="aus dem 3D-Drucker.">
          <p>
            Bild links, Text rechts. Mit <code>reverse</code> wird die Seite getauscht. Ein Foto in
            Blob-Form (<code>frame="blob"</code>) und ein Sticker sind die erlaubte Dosis an
            Verspieltheit pro Block. Das Foto bringt Kontur und Versatz-Schatten selbst mit, also nie
            zusätzlich auf einen <code>BaseBlob</code> legen: zwei Umrisse übereinander passen nie genau.
          </p>
        </BaseHeading>
        <BaseButton variant="primary" to="/">Zu den Produkten</BaseButton>
      </BaseMediaText>
    </BaseSection>

    <BaseSection tone="light">
      <BaseMediaText reverse>
        <template #media>
          <BaseImage :src="samplePhoto" alt="Holzprodukte der Schülerfirma" frame="organic" ratio="3 / 4" />
        </template>

        <BaseHeading eyebrow="Media + Text, reverse" title="Handwerk" highlight="mit der BBS II." />
        <p>
          Gleicher Baustein, Bild rechts. Auf kleinen Bildschirmen stehen Bild und Text immer
          untereinander, das Bild zuerst.
        </p>
        <p>
          Ruhige Alternative zum Blob-Foto: ein Foto mit organischen Ecken (<code>frame="organic"</code>),
          gern im Hochformat. Ein Sticker an der Kante ist erlaubt. Pro Block entweder Blob-Foto oder
          organisches Foto, nie beides.
        </p>
        <BaseSticker tone="cream" tilt="right">Kooperation mit der BBS II</BaseSticker>
      </BaseMediaText>
    </BaseSection>

    <BaseSection tone="cream" spacing="md">
      <h3 id="karten" class="sub-title">Karten</h3>
      <BaseCardGrid>
        <BaseCard title="Schlüsselanhänger" tag="3D-Druck" href="#karten">
          <template #media>
            <BaseImage :src="samplePhoto" alt="" ratio="4 / 3" />
          </template>
          <p>Bunte Anhänger aus recyceltem Filament, jedes Stück ein Unikat.</p>
        </BaseCard>
        <BaseCard title="Holzmöbel" tag="Handwerk" href="#karten">
          <template #media>
            <BaseImage :src="samplePhoto" alt="" ratio="4 / 3" />
          </template>
          <p>Handgefertigt in Kooperation mit der BBS II.</p>
        </BaseCard>
        <BaseCard title="Karte ohne Bild" tag="Termin">
          <p>Für Termine, Hinweise oder kurze Infos. Ohne Link kein Hover-Effekt.</p>
          <template #footer>
            <strong><time datetime="2027-03-14">14.03.2027</time></strong>
          </template>
        </BaseCard>
        <BaseCard title="Mit Icon statt Foto" tag="Bite" href="#karten" :icon="Croissant">
          <p>Fehlt ein Foto, zeigt <code>icon</code> ein Icon auf Creme in Fotogröße.</p>
        </BaseCard>
        <BaseCard title="Kompakt mit Icon" tag="Verwaltung" href="#karten" :icon="Croissant" compact>
          <p>Mit <code>compact</code> steht das Icon klein über dem Titel, z. B. im Admin-Dashboard.</p>
        </BaseCard>
      </BaseCardGrid>
      <p class="note">
        Mit <code>href</code> oder <code>to</code> ist die ganze Karte ein Link: Der Titel ist der Linktext,
        die Karte hebt sich beim Hover und das Foto zoomt leicht (kein Pfeil). In einer
        verlinkten Karte steht kein weiterer Link oder Button. Fehlt ein Foto, hält eine Creme-Fläche mit
        <code>BaseIconBadge</code> die Karten gleich hoch: dafür die Prop <code>icon</code> nutzen. Für dichte Raster
        vieler kurzer Karten (Admin-Dashboard) setzt <code>compact</code> das Icon klein über den Titel. Mehrere Karten
        stehen immer in <code>BaseCardGrid</code> (<code>columns</code> auto/2/3, <code>as</code> div/ul/ol): auf dem
        Handy untereinander, ab 48rem eigener Breite nebeneinander, alle gleich hoch.
      </p>

      <h3 id="polaroid" class="sub-title">Test: Polaroid-Karte (BasePolaroid)</h3>
      <p class="note">
        Entwurf für Archiv und Termine: Foto im weißen Rahmen mit breitem Rand unten, das Datum
        (<code>date</code>) immer als Creme-Sticker mittig auf der Unterkante des Fotos, gegen die Karte
        geneigt. Eine <code>description</code> wird nach drei Zeilen abgeschnitten; der ganze Text steht
        in der <code>BaseLightbox</code> (Slot <code>info</code>) unter dem Foto und „Bild x von y“, weiß auf dem
        dunklen Grund. Termine ohne Foto öffnen nur den Text. Hat ein Termin mehrere Fotos, liegt ein Blatt
        dahinter (nie mehr, auch bei vielen Fotos); beim Hover fächert es sich auf. Ecken organisch wie
        alle Karten, leicht und abwechselnd schräg wie die Karten auf der Startseite. Ein Klick öffnet alle Fotos
        in der <code>BaseLightbox</code>.
      </p>
      <div class="polaroid-demo">
        <BasePolaroid
          v-for="(event, i) in polaroidEvents"
          :key="event.title"
          :title="event.title"
          :date="event.date"
          :description="event.description"
          :src="event.photos > 0 ? samplePhoto : undefined"
          :alt="event.photos > 0 ? `Foto von ${event.title}` : ''"
          :photo-count="event.photos"
          :tilt="i % 2 === 0 ? 'left' : 'right'"
          :open-label="event.photos > 0 ? `${event.photos === 1 ? 'Foto' : `${event.photos} Fotos`} und Infos zu ${event.title} ansehen` : `Infos zu ${event.title} ansehen`"
          @open="openPolaroid(event)"
        >
          <p class="polaroid-meta">
            <BaseIcon :icon="event.photos > 1 ? Images : MapPin" size="sm" />
            {{ event.photos > 1 ? `${event.photos} Fotos` : event.location }}
          </p>
        </BasePolaroid>
      </div>

      <BaseLightbox
        v-model:open="polaroidOpen"
        :images="polaroidImages"
        :title="polaroidEvent?.title ?? ''"
      >
        <template v-if="polaroidEvent" #info>
          <div class="event-info">
            <BaseDateSticker :date="polaroidEvent.date" />
            <h2 class="event-info__title">{{ polaroidEvent.title }}</h2>
            <p class="polaroid-meta"><BaseIcon :icon="MapPin" size="sm" /> {{ polaroidEvent.location }}</p>
            <p v-if="polaroidEvent.description">{{ polaroidEvent.description }}</p>
          </div>
        </template>
      </BaseLightbox>
    </BaseSection>

    <!-- Info blocks -->
    <BaseSection id="infobausteine" tone="light" spacing="md">
      <BaseHeading eyebrow="Komponenten" title="Infobausteine" :level="2">
        <p>
          Für Fakten, Übersichten und Termine: <code>BaseIconBadge</code>, <code>BaseInfoCard</code>,
          <code>BaseFeatureList</code>, <code>BaseSectionHead</code> und <code>BaseEventList</code>. Alle reagieren auf ihren eigenen Platz
          (Container Queries), nicht auf den Bildschirm.
        </p>
      </BaseHeading>

      <h3 class="sub-title">BaseIconBadge</h3>
      <div class="demo-row">
        <BaseIconBadge :icon="CalendarDays" />
        <BaseIconBadge :icon="Printer" tone="cream" />
        <BaseIconBadge :icon="Hammer" tone="cream" shape="blob" size="lg" />
        <BaseIconBadge :icon="Croissant" shape="blob" size="lg" />
        <span class="note">Blau auf Weiß/Creme, Creme auf Weiß. Rein dekorativ, der Text daneben trägt die Bedeutung.</span>
      </div>

      <h3 class="sub-title">BaseInfoCard</h3>
      <div class="demo-row">
        <BaseInfoCard label="Nächster Stand" :icon="CalendarDays">
          <time datetime="2027-03-14">So., 14. März 2027</time>
          <template #detail>Wirtschaft-Live-Messe, BBS I Lüneburg</template>
        </BaseInfoCard>
        <BaseInfoCard label="Ohne Icon">
          Kurzer Fakt
        </BaseInfoCard>
      </div>
      <p class="note">
        Ein wichtiger Fakt pro Bereich (z. B. im Hero). Das Icon erscheint erst ab Tablet-Breite, damit der
        Fakt auf dem Handy Platz hat. Der Slot <code>media</code> nimmt etwas Breites unter dem Fakt auf,
        z. B. die Karte auf der Kontaktseite; die Karte ist dann so breit wie ihr Platz.
      </p>

      <h3 class="sub-title">BaseFeatureList</h3>
      <BaseFeatureList :items="featureItems" :level="4" />
      <p class="note">
        Gleichwertige Punkte nebeneinander (ab 48rem eigener Breite), auf dem Handy untereinander. Der Link ist
        optional und nennt sein Ziel.
      </p>

      <h3 class="sub-title">BaseSectionHead</h3>
      <BaseSectionHead>
        <BaseHeading eyebrow="Termine" title="Kopf mit Aktion" :level="3" />
        <template #action>
          <BaseButton variant="text" to="/termine" curl>Alle Termine</BaseButton>
        </template>
      </BaseSectionHead>
      <p class="note">
        Überschrift links, eine Aktion rechts unten bündig; auf dem Handy untereinander. Für Abschnitte, die zu einer
        Übersichtsseite führen.
      </p>

      <h3 class="sub-title">BaseEventList</h3>
      <BaseEventList :events="sampleEvents" :level="4">
        <template #empty><p>Gerade stehen keine Termine fest.</p></template>
      </BaseEventList>
      <p class="note">
        Termine so, wie die API sie liefert (<code>listPublicEvents()</code>). Großes Datum, Linien zwischen den Zeilen, optionale
        Beschreibung; ohne Termine zeigt der Slot <code>empty</code> einen Hinweis. Funktioniert auch auf dunklen
        Abschnitten: Linien und Tag folgen <code>--color-line</code> und <code>--color-highlight</code>.
      </p>
    </BaseSection>

    <!-- Dark section -->
    <BaseSection tone="dark">
      <div class="dark-demo">
        <BaseHeading
          eyebrow="Dunkler Abschnitt"
          title="Kommt vorbei!"
          highlight="Wir freuen uns auf euch."
          inverse
        >
          <p>
            Mit <code>tone="dark"</code> und <code>inverse</code> an der Überschrift. Schatten werden hier
            automatisch Terrakotta.
          </p>
          <p>
            <strong>Nie als letzter Abschnitt vor dem Footer:</strong> Der Footer ist ebenfalls Dunkelblau,
            beide würden zu einer Fläche verschmelzen und das Seitenende wäre nicht mehr zu erkennen. Der
            letzte Abschnitt einer Seite ist immer <code>light</code> oder <code>cream</code>. Darum steht
            dieser Abschnitt hier auch nicht am Ende.
          </p>
        </BaseHeading>
        <div class="demo-row">
          <BaseButton variant="accent" to="/kontakt">Kontakt aufnehmen</BaseButton>
          <BaseSticker tone="cream" tilt="right">Kommt vorbei!</BaseSticker>
        </div>
        <BaseDecor kind="swirl" class="dark-demo__rays" />
      </div>
    </BaseSection>
    <!-- Playful accents -->
    <BaseSection id="akzente" tone="light" spacing="md">
      <BaseHeading eyebrow="Komponenten" title="Spielerische Akzente" :level="2">
        <p>
          Mit Maß einsetzen, auch mehrere der gleichen Art: Akzente gehören an Ränder und Ecken, nie auf
          Text, Buttons oder in die Schutzzone des Logos. Faustregel: eine Gruppe pro Ecke, und zwei
          gleiche nebeneinander nur mit deutlichem Unterschied in Farbe und Größe, nie „nur ein bisschen
          größer“. Ein Blob ragt weit aus seinem Bild heraus, damit er als eigene Form lesbar ist.
          <strong>Überlappung ist immer klar definiert:</strong> Ein Akzent an einem Bild sitzt mit seinem
          Mittelpunkt genau auf einer Ecke oder Kante (halb drinnen, halb draußen) oder steht komplett
          daneben, nie „ein bisschen“ darüber. Neben dem Bild bleibt dafür genug Platz, damit nichts am
          Bildschirmrand abgeschnitten wird. Sticker sind auch die
          „Pills“ der Seite (Hinweise wie „Bald hier“, das Label von <code>BaseFrame</code>); eigene
          Pill-Komponenten gibt es nicht. Meist ein Sticker pro Abschnitt, weil er Text trägt; zwei nur in
          verschiedenen Farben und nicht direkt nebeneinander (Startseiten-Hero: Terrakotta-Notiz, blaues
          Rahmen-Label). Wirkt ein Abschnitt unruhig, zuerst einen Akzent streichen. Blobs und Deko sind rein
          dekorativ (<code>aria-hidden</code>), Sticker bleiben lesbar; alle werden vom Elternelement positioniert.
        </p>
      </BaseHeading>

      <h3 class="sub-title">BaseBlob</h3>
      <div class="accent-grid">
        <figure v-for="color in ['cream', 'sage', 'terracotta', 'blue'] as const" :key="color">
          <BaseBlob :color="color" :shape="color === 'sage' || color === 'blue' ? 2 : 1" />
          <figcaption><code>{{ color }}</code></figcaption>
        </figure>
        <figure>
          <BaseBlob color="cream" offset />
          <figcaption><code>offset</code></figcaption>
        </figure>
      </div>

      <h3 class="sub-title">BaseShape: große Hintergrundformen</h3>
      <p class="note">
        Viel größer als ein <code>BaseBlob</code> und ruhiger: hinter einem ganzen Abschnitt, an dessen Rand,
        meist vom Abschnitt angeschnitten (Startseite). Nie hinter einem einzelnen Bild (dafür
        <code>BaseBlob</code> oder <code>BaseImage frame="blob"</code>) und nie auf Text.
        <code>solid</code> ist eine gefüllte Fläche: Weiß auf Creme (Startseiten-Hero), Creme auf Weiß.
        <code>outline</code> (Linie so stark wie die Schnecken, 12 %) und <code>circle</code> (zarte runde Fläche, 10 %, klare
        Kante) sind für dunkle Abschnitte, in Creme oder Blau. Position und Größe kommen vom Elternelement;
        in einer <code>BaseSection</code> gehören sie in den Slot <code>backdrop</code>, dann sitzen sie am
        Seitenrand statt in der Inhaltsspalte (Über-uns-Seite, Bite).
      </p>
      <div class="shape-demo">
        <figure>
          <div class="shape-demo__stage shape-demo__stage--cream">
            <BaseShape variant="solid" color="white" class="shape-demo__solid" />
          </div>
          <figcaption><code>solid</code> <code>white</code></figcaption>
        </figure>
        <figure>
          <div class="shape-demo__stage shape-demo__stage--dark">
            <BaseShape variant="outline" color="cream" class="shape-demo__outline" />
            <BaseShape variant="circle" color="blue" class="shape-demo__circle" />
          </div>
          <figcaption><code>outline</code> <code>cream</code> und <code>circle</code> <code>blue</code></figcaption>
        </figure>
      </div>

      <h3 class="sub-title">BaseSticker</h3>
      <p class="note">
        Drei Farben, sonst keine: <code>terracotta</code> (Standard, immer blauer Schatten, auch auf
        Dunkel), <code>blue</code> (weiße Schrift, Terrakotta-Schatten, auch auf Dunkel), <code>cream</code>.
        Fläche und Schatten haben nie dieselbe Farbe. Immer Überschriftenschrift, fett, leicht
        schräg (<code>tilt</code> left/right). Gleiche Komponente für kurze Notizen, Hinweise im Text
        („Bald hier“) und das Label von <code>BaseFrame</code>.
      </p>
      <div class="demo-row demo-row--roomy">
        <BaseSticker>Mit Ideen gemacht!</BaseSticker>
        <BaseSticker tone="blue" tilt="right">Neu im Sortiment</BaseSticker>
        <BaseSticker tone="cream">Handmade</BaseSticker>
      </div>

      <h3 class="sub-title">BaseDecor</h3>
      <p class="note">
        Deko aus unseren Produkten, mehr gibt es nicht: <code>swirl</code> (Pizzaschnecke, Linie),
        <code>salt</code> (kleiner Haufen Salzkörner, gefüllt) und <code>grain</code> (ein einzelnes Korn,
        locker neben die Haufen gestreut, damit es nicht aufgeräumt wirkt). Farben Terrakotta, Blau, Salbei,
        auf Dunkel <code>cream</code>, als ruhiger Akzent auf Creme <code>white</code> (Produktseite); <code>spin</code> dreht nur die Schnecke.
      </p>
      <div class="demo-row demo-row--roomy">
        <BaseDecor kind="swirl" />
        <BaseDecor kind="swirl" color="blue" spin />
        <BaseDecor kind="swirl" color="sage" />
        <BaseDecor kind="salt" />
        <BaseDecor kind="salt" color="blue" />
        <BaseDecor kind="salt" color="sage" />
        <BaseDecor kind="grain" color="blue" size="sm" />
        <BaseDecor kind="grain" size="sm" />
      </div>

      <h3 class="sub-title">Größen: sm, md, lg</h3>
      <div class="demo-row demo-row--roomy demo-row--bottom">
        <BaseDecor kind="salt" color="blue" size="sm" />
        <BaseDecor kind="salt" color="blue" />
        <BaseDecor kind="salt" color="blue" size="lg" />
        <BaseDecor kind="swirl" size="sm" />
        <BaseDecor kind="swirl" />
        <BaseDecor kind="swirl" size="lg" />
      </div>
      <p class="note">
        Die Stufen springen deutlich (1,5 / 4 / 8 rem), die Linien bleiben gleich stark. Nebeneinander
        immer mit klarem Kontrast: eine Stufe Abstand oder mehr und dazu eine andere Farbe, ideal auch
        eine andere Form (Blob rund, Salzkörner gefüllt, Schnecke aus einer Linie, Sticker eckig).
      </p>
    </BaseSection>

  </main>
</template>

<style scoped>
code {
  padding: 0.1em 0.35em;
  border-radius: var(--radius-sm);
  background: var(--color-cream);
  font-size: 0.85em;
}

.sub-title {
  margin: var(--space-lg) 0 var(--space-sm);
  font-family: var(--font-body), sans-serif;
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
  text-transform: uppercase;
}

.note {
  margin-top: var(--space-sm);
  font-size: var(--text-sm);
}

/* Intro */
.intro {
  display: grid;
  grid-template-columns: 1fr;
  align-items: center;
  gap: var(--space-xl);
}

.intro__art {
  position: relative;
  width: 100%;
  max-width: 22rem;
  margin: 0 auto;
}

.intro__image {
  position: relative;
  width: 78%;
  margin: 11%;
}

.intro__rays {
  position: absolute;
  top: 0;
  right: 0;
}

.intro__dots {
  position: absolute;
  right: -1.5rem;
  bottom: -1rem;
}

/* Sticks out well beyond the blob's left edge, so it reads as a separate layer */
.intro__sticker {
  position: absolute;
  bottom: 10%;
  left: -22%;
}

/* BaseShape demo: shapes cut off by their stage, like on a section edge */
.shape-demo {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(18rem, 100%), 1fr));
  gap: var(--space-md);
  margin-top: var(--space-md);
}

.shape-demo figure {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  margin: 0;
  font-size: var(--text-sm);
}

.shape-demo__stage {
  position: relative;
  height: 14rem;
  overflow: hidden;
  border-radius: var(--radius-md);
}

.shape-demo__stage > * {
  position: absolute;
}

.shape-demo__stage--cream {
  background: var(--color-cream);
}

.shape-demo__stage--dark {
  background: var(--color-ink);
}

.shape-demo__solid {
  top: 1rem;
  right: -3rem;
  width: 16rem;
  height: 14rem;
  transform: rotate(-15deg);
}

.shape-demo__outline {
  top: 1rem;
  left: -5rem;
  width: 12rem;
  height: 12rem;
  transform: rotate(-25deg);
}

.shape-demo__circle {
  right: -3rem;
  bottom: -2rem;
  width: 10rem;
  height: 10rem;
}

/* Logo */
.logo-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(17rem, 100%), 1fr));
  gap: var(--space-lg);
  margin-top: var(--space-lg);
}

.logo-card {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  font-size: var(--text-sm);
}

.logo-card__stage {
  height: 11rem;
  padding: var(--space-md);
  border: var(--border);
  border-radius: var(--radius-md);
}

.logo-card__stage--light {
  background: var(--color-cream);
}

.logo-card__stage--dark {
  background: var(--color-ink);
}

.logo-card__img {
  width: 100%;
  height: 100%;
  object-fit: contain;
}

.logo-card__name {
  margin-top: var(--space-xs);
  font-size: var(--text-lg);
}

.rule-list {
  display: grid;
  gap: var(--space-sm);
  max-width: 48rem;
  margin: 0;
  padding-left: var(--space-md);
}

/* Clear space: grey outline = logo, terracotta box = clear space.
   PRINT&BITE is 157 of 1514 units tall, so half its height is 5.2 % of the logo width */
.logo-clearspace {
  --logo-width: 20rem;

  display: inline-block;
  padding: calc(var(--logo-width) * 0.052);
  border: 2px dashed var(--color-terracotta);
  background: var(--color-cream);
}

.logo-clearspace__img {
  width: var(--logo-width);
  outline: 1px dashed var(--color-grey);
}

.logo-donts {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(13rem, 100%), 1fr));
  gap: var(--space-md);
}

.logo-dont {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  margin: 0;
  font-size: var(--text-sm);
}

.logo-dont figcaption {
  display: flex;
  align-items: center;
  gap: var(--space-xs);
}

.logo-dont__x {
  color: var(--color-error);
}

.logo-dont__stage {
  display: grid;
  place-items: center;
  height: 8rem;
  overflow: hidden;
  border: 2px solid var(--color-error);
  border-radius: var(--radius-md);
  background: var(--color-cream);
}

.logo-dont__img {
  width: 75%;
}

.logo-dont--stretch .logo-dont__img {
  transform: scale(1.3, 0.7);
}

.logo-dont--rotate .logo-dont__img {
  transform: rotate(-8deg);
}

.logo-dont--shadow .logo-dont__img {
  filter: drop-shadow(var(--shadow-offset) var(--color-terracotta));
}

.logo-dont--photo .logo-dont__stage {
  background: center / cover;
}

/* Icons */
.icon-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(8.5rem, 100%), 1fr));
  gap: var(--space-sm);
  margin: 0;
  padding: 0;
  list-style: none;
}

.icon-tile {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-xs);
  padding: var(--space-sm);
  border: var(--border);
  border-radius: var(--radius-md);
  background: var(--color-cream);
  font-size: var(--text-xs);
}

.icon-size,
.icon-inline {
  display: inline-flex;
  align-items: center;
  gap: var(--space-xs);
  font-size: var(--text-sm);
}

.icon-inline--blue {
  color: var(--color-blue);
}

.icon-button {
  display: grid;
  place-items: center;
  width: 2.5rem;
  height: 2.5rem;
  border: var(--border);
  border-radius: 50%;
  background: transparent;
  color: var(--color-ink);
  cursor: pointer;
}

.demo-row + .demo-row--dark {
  margin-top: var(--space-sm);
}

@media (hover: hover) {
  .icon-button:hover {
    background: var(--color-cream);
  }
}

/* Colours */
.swatches {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(10rem, 100%), 1fr));
  gap: var(--space-md);
  margin: var(--space-lg) 0 0;
  padding: 0;
  list-style: none;
}

.swatch {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  font-size: var(--text-sm);
}

.swatch__color {
  height: 5rem;
  border: var(--border);
  border-radius: var(--radius-md);
}

/* Contrast */
.contrast-table {
  width: 100%;
  max-width: 56rem;
  border-collapse: collapse;
  font-size: var(--text-sm);
}

.contrast-table th,
.contrast-table td {
  padding: var(--space-xs) var(--space-sm) var(--space-xs) 0;
  border-bottom: 1px solid var(--color-grey);
  overflow-wrap: anywhere;
  text-align: left;
  vertical-align: middle;
}

.contrast-sample {
  display: inline-grid;
  place-items: center;
  width: 2.5rem;
  height: 2.5rem;
  border: var(--border);
  border-radius: var(--radius-sm);
  font-weight: var(--weight-bold);
}

.contrast-fails {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-sm) var(--space-lg);
  margin: 0;
  padding: 0;
  font-size: var(--text-sm);
  list-style: none;
}

.contrast-fails li {
  display: inline-flex;
  align-items: center;
  gap: var(--space-xs);
}

/* Typography */
.type-scale {
  margin: var(--space-lg) 0 0;
  padding: 0;
  list-style: none;
}

.type-scale__row {
  display: grid;
  grid-template-columns: 8rem 1fr;
  align-items: baseline;
  gap: var(--space-sm);
  padding: var(--space-xs) 0;
  border-bottom: 1px solid var(--color-grey);
}

.type-scale__row .is-display {
  font-family: var(--font-display), serif;
  font-weight: var(--weight-heading);
  letter-spacing: var(--tracking-heading);
  line-height: var(--leading-heading);
}

/* Tokens */
.tokens-grid {
  display: grid;
  grid-template-columns: 1fr;
  gap: var(--space-xl);
}

.spacing,
.radii {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
  margin: 0;
  padding: 0;
  list-style: none;
}

.spacing li {
  display: grid;
  grid-template-columns: 7rem 5rem 1fr;
  align-items: center;
  gap: var(--space-sm);
  font-size: var(--text-sm);
}

.spacing__bar {
  height: 0.75rem;
  border-radius: var(--radius-pill);
  background: var(--color-blue);
}

.radii {
  flex-direction: row;
  flex-wrap: wrap;
  gap: var(--space-md);
}

.radii li {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  font-size: var(--text-sm);
}

.radii__box {
  width: 6rem;
  height: 4rem;
  border: var(--border);
  background: var(--color-cream);
}

.shadows {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-lg);
}

.shadows__box {
  display: grid;
  place-items: center;
  width: 11rem;
  height: 5rem;
  border: var(--border);
  border-radius: var(--radius-md);
  background: var(--color-white);
  box-shadow: var(--shadow-offset) var(--shadow-color);
  font-size: var(--text-sm);
  text-align: center;
}

.shadows__box--dark {
  --shadow-color: var(--color-terracotta);

  border-color: var(--color-ink);
  background: var(--color-ink);
  color: var(--color-white);
}

/* Demos */
.demo-rows {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
  margin-top: var(--space-lg);
}

.demo-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--space-md);
}

/* Dark demo surface: sets the same surface tokens as BaseSection tone="dark" */
.demo-row--dark {
  --shadow-color: var(--color-terracotta);
  --color-fg: var(--color-white);
  --color-bg: var(--color-ink);

  padding: var(--space-md);
  border-radius: var(--radius-md);
  background: var(--color-ink);
  color: var(--color-white);
}

.demo-row--dark code {
  background: transparent;
  box-shadow: inset 0 0 0 1px var(--color-grey);
}

.demo-row--roomy {
  gap: var(--space-xl);
  padding: var(--space-xs) 0;
}

.demo-row--bottom {
  align-items: flex-end;
}

.demo-form {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
  padding: var(--space-lg);
  border-radius: var(--radius-organic);
  background: var(--color-cream);
}

/* Intrinsic: two fields side by side only where both get 14rem, no query needed */
.demo-form__row {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(14rem, 100%), 1fr));
  gap: var(--space-md);
}

.demo-form__submit {
  align-self: flex-start;
}

.image-frames {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(12rem, 100%), 1fr));
  gap: var(--space-xl);
}

.slider-demo {
  max-width: 28rem;
}

.frame-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(13rem, 100%), 1fr));
  align-items: center;
  gap: var(--space-xl);
  padding: var(--space-md);
}

.blob-stage {
  position: relative;
  display: grid;
  place-items: center;
  max-width: 28rem;
  margin: 0 auto;
}

.blob-stage__image {
  position: relative;
  width: 78%;
  margin: 11%;
}

.blob-stage__sticker {
  position: absolute;
  top: var(--space-sm);
  right: 0;
}


.accent-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(8rem, 100%), 1fr));
  gap: var(--space-lg);
}

.accent-grid figure {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: var(--space-xs);
  margin: 0;
  font-size: var(--text-sm);
}

.dark-demo {
  position: relative;
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-lg);
}

.dark-demo code {
  background: transparent;
  box-shadow: inset 0 0 0 1px var(--color-grey);
}

.dark-demo__rays {
  position: absolute;
  top: 0;
  right: 0;
}

/* Mobile first: one column by default. Token lists side by side from 48rem; the intro
   only from 64rem, below that its sticker would overlap the text */
@media (min-width: 48rem) {
  .tokens-grid {
    grid-template-columns: 1fr 1fr;
  }
}

@media (min-width: 64rem) {
  .intro {
    grid-template-columns: 1.2fr 1fr;
  }

  .intro__art {
    margin-right: 0;
  }
}

/* Polaroid test: room around the tilted cards and the sheets behind them */
.polaroid-demo {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(18rem, 100%), 1fr));
  gap: var(--space-xl) var(--space-lg);
  margin-block: var(--space-lg);
  padding: var(--space-sm);
}


.polaroid-meta {
  display: flex;
  align-items: center;
  gap: var(--space-xs);
}

/* Event info in the lightbox (prototype for Archiv) */
.event-info {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-sm);
}

.event-info__title {
  font-size: var(--text-xl);
}
</style>
