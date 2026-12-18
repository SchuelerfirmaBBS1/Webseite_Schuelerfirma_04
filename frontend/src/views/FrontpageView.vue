
<script setup lang="ts">
import { computed, ref } from 'vue'
import { events } from '../data/events'
import { useI18n } from 'vue-i18n'

const { t } = useI18n({ useScope: 'global' })

// ========================================
// DATE HELPERS
// ========================================

/**
 * Converts a date in DD.MM.YYYY format into a Date object.
 * Returns null if the date is invalid.
 */
function parseEventDate(dateString: string): Date | null {
  const match = /^(\d{2})\.(\d{2})\.(\d{4})$/.exec(dateString)

  if (!match) return null

  const day = Number(match[1])
  const month = Number(match[2])
  const year = Number(match[3])

  const date = new Date(0)
  date.setHours(0, 0, 0, 0)
  date.setFullYear(year, month - 1, day)

  if (
    date.getFullYear() !== year ||
    date.getMonth() !== month - 1 ||
    date.getDate() !== day
  ) {
    return null
  }

  return date
}

// ========================================
// UPCOMING EVENTS
// ========================================

const upcomingEvents = computed(() => {
  const today = new Date()
  today.setHours(0, 0, 0, 0)

  return events
    .flatMap((event) => {
      const parsedDate = parseEventDate(event.startDate)

      if (!parsedDate || parsedDate < today) {
        return []
      }

      return [{
        ...event,
        parsedDate,
      }]
    })
    .sort(
      (a, b) =>
        a.parsedDate.getTime() - b.parsedDate.getTime()
    )
    .slice(0, 3)
})

// ========================================
// EVENT FORMATTING
// ========================================

function getDay(dateString: string): string {
  const date = parseEventDate(dateString)

  if (!date) return ''

  return String(date.getDate()).padStart(2, '0')
}

function getMonth(dateString: string): string {
  const date = parseEventDate(dateString)

  if (!date) return ''

  return t(`home.events.months.${date.getMonth() + 1}`)
}

// ========================================
// CONTACT FORM
// ========================================

const contactForm = ref({
  firstName: '',
  lastName: '',
  email: '',
  subject: '',
  message: '',
})

const contactFeedback = ref('')

const contactFeedbackType = ref<'success' | 'error' | ''>('')

// ========================================
// CONTACT SUBMISSION
// ========================================

/**
 * The contact form is currently not connected
 * to a backend or email service.
 */
function handleContactSubmit(): void {
  contactFeedback.value = t('home.contact.notConnected')
  contactFeedbackType.value = 'error'
}
</script>

<template>
  <main class="home">

    <!-- HERO -->
    <section class="hero">
      <div class="hero-content">

        <div class="hero-copy">
          <div class="hero-heading-row">
            <div class="hero-heading">
              <span class="headline-one">
                {{ t('home.hero.headlineOne') }}
              </span>

              <span class="headline-two">
                {{ t('home.hero.headlineTwo') }}
              </span>

              <span class="headline-three">
                {{ t('home.hero.headlineThree') }}
              </span>

              <span class="headline-four">
                {{ t('home.hero.headlineFour') }}
              </span>
            </div>
          </div>

          <div class="hero-actions">
            <RouterLink to="/produkte" class="primary-link">
              {{ t('home.hero.products') }}
              <span aria-hidden="true">↗</span>
            </RouterLink>

            <a href="#ueber-uns" class="secondary-link">
              {{ t('home.hero.team') }}
            </a>
          </div>
        </div>

        <div class="hero-visual">
          <div class="hero-shapes" aria-hidden="true">
            <div class="hero-shape hero-shape-orange"></div>
            <div class="hero-shape hero-shape-main"></div>
          </div>

          <img
            src="/images/hero_image.png"
            :alt="t('home.hero.imageAlt')"
            class="hero-image"
            fetchpriority="high"
            decoding="async"
          />
        </div>

      </div>
    </section>

    <!-- PRODUCT TEASER -->
    <section id="produkte" class="products-section">
      <div class="products-teaser-container">

        <div class="products-teaser-heading">
          <div>
            <h2>
              {{ t('home.products.title') }}
              <span>{{ t('home.products.titleAccent') }}</span>
            </h2>
          </div>
        </div>

        <div class="products-teaser-grid">

          <!-- PRINT -->
          <RouterLink
            to="/produkte#bereich-print"
            class="products-teaser-card print-teaser"
          >
            <div class="teaser-visual">
              <img
                class="teaser-image"
                src="/images/3D-Druck.png"
                :alt="t('home.products.printAlt')"
                loading="lazy"
                decoding="async"
              />

              <div
                class="teaser-image-overlay"
                aria-hidden="true"
              ></div>

              <span class="teaser-number">01 / PRINT</span>

              <span
                class="teaser-decoration print-decoration"
                aria-hidden="true"
              >✳</span>

              <span class="teaser-word">PRINT</span>

              <span class="teaser-tag">
                {{ t('home.products.printTag') }}
              </span>
            </div>

            <div class="teaser-info">
              <div>
                <h3>{{ t('home.products.printTitle') }}</h3>
                <p>{{ t('home.products.printDescription') }}</p>
              </div>

              <span class="teaser-arrow" aria-hidden="true">↗</span>
            </div>
          </RouterLink>

          <!-- HANDWERK -->
          <RouterLink
            to="/produkte"
            class="products-teaser-card handwerk-teaser"
          >
            <div class="teaser-visual">
              <img
                class="teaser-image"
                src="/images/Handwerk.png"
                :alt="t('home.products.handwerkAlt')"
                loading="lazy"
                decoding="async"
              />

              <div
                class="teaser-image-overlay"
                aria-hidden="true"
              ></div>

              <span class="teaser-number">
                02 / {{ t('home.products.handwerkName') }}
              </span>

              <span
                class="teaser-decoration handwerk-decoration"
                aria-hidden="true"
              >✳</span>

              <span class="teaser-word">
                {{ t('home.products.handwerkName') }}
              </span>

              <span class="teaser-tag">
                {{ t('home.products.handwerkTag') }}
              </span>
            </div>

            <div class="teaser-info">
              <div>
                <h3>{{ t('home.products.handwerkTitle') }}</h3>
                <p>{{ t('home.products.handwerkDescription') }}</p>
              </div>

              <span class="teaser-arrow" aria-hidden="true">↗</span>
            </div>
          </RouterLink>

        </div>

        <!-- BITE -->
        <div class="products-bite-note">
          <div class="bite-note-copy">
            <span class="bite-note-label">
              {{ t('home.products.biteLabel') }}
            </span>

            <p>{{ t('home.products.biteDescription') }}</p>
          </div>

          <span class="bite-note-word" aria-hidden="true">BITE</span>
        </div>

      </div>
    </section>

    <!-- SUSTAINABILITY -->
    <section class="sustainability-section">
      <div class="sustainability-copy">

        <div class="sustainability-kicker">
          <span aria-hidden="true"></span>
          {{ t('home.sustainability.kicker') }}
        </div>

        <h2>
          {{ t('home.sustainability.title') }}
          <span>{{ t('home.sustainability.titleAccent') }}</span>
        </h2>

        <p class="sustainability-lead">
          {{ t('home.sustainability.lead') }}
        </p>

        <p class="sustainability-description">
          {{ t('home.sustainability.description') }}
        </p>

        <a
          href="https://www.recyclingfabrik.com/"
          target="_blank"
          rel="noopener noreferrer"
          class="sustainability-link"
        >
          {{ t('home.sustainability.link') }}
          <span aria-hidden="true">↗</span>
        </a>

      </div>

      <RouterLink to="/wasserquiz" class="sustainability-quiz">
        <div class="quiz-copy">
          <span class="quiz-label">
            {{ t('home.sustainability.quizLabel') }}
          </span>

          <h3>{{ t('home.sustainability.quizTitle') }}</h3>

          <span class="quiz-link">
            {{ t('home.sustainability.quizLink') }}
            <span aria-hidden="true">↗</span>
          </span>
        </div>

        <div class="quiz-decoration" aria-hidden="true">?</div>
      </RouterLink>
    </section>

    <!-- UPCOMING EVENTS -->
    <section class="events-preview-section">
      <div class="events-preview-heading">

        <div class="events-heading-copy">
          <p class="eyebrow">
            {{ t('home.events.eyebrow') }}
          </p>

          <h2>
            {{ t('home.events.title') }}
            <span>{{ t('home.events.titleAccent') }}</span>
          </h2>

          <p class="events-intro">
            {{ t('home.events.intro') }}
          </p>
        </div>

        <RouterLink to="/termine" class="all-events-link">
          {{ t('home.events.allEvents') }}
          <span aria-hidden="true">↗</span>
        </RouterLink>

      </div>

      <div
        v-if="upcomingEvents.length > 0"
        class="events-preview-grid"
      >
        <article
          v-for="(event, index) in upcomingEvents"
          :key="event.name + event.startDate"
          class="event-preview-card"
        >
          <div class="event-card-top">
            <span class="event-card-index">
              0{{ index + 1 }} / 03
            </span>

            <span class="event-card-mark" aria-hidden="true">
              ✳
            </span>
          </div>

          <div class="event-date">
            <span class="event-day">
              {{ getDay(event.startDate) }}
            </span>

            <span class="event-month">
              {{ getMonth(event.startDate) }}
            </span>
          </div>

          <div class="event-details">
            <h3>{{ event.name }}</h3>

            <div class="event-meta">

              <span v-if="event.startTime || event.endTime">
                <span class="event-meta-icon" aria-hidden="true">
                  ◷
                </span>

                <template v-if="event.startTime">
                  {{ event.startTime }}
                </template>

                <template v-if="event.startTime && event.endTime">
                  –
                </template>

                <template v-if="event.endTime">
                  {{ event.endTime }}
                </template>
              </span>

              <span v-if="event.location">
                <span class="event-meta-icon" aria-hidden="true">
                  ⌖
                </span>

                {{ event.location }}
              </span>

            </div>

            <p
              v-if="event.description"
              class="event-description"
            >
              {{ event.description }}
            </p>
          </div>

          <div class="event-card-bottom">
            <span>{{ t('home.events.team') }}</span>
            <span aria-hidden="true">↗</span>
          </div>

        </article>
      </div>

      <div v-else class="no-events">
        <span class="no-events-symbol" aria-hidden="true">✳</span>

        <p>{{ t('home.events.empty') }}</p>

        <span>{{ t('home.events.emptyHint') }}</span>
      </div>

      <div class="events-preview-footer">
        <span>{{ t('home.events.footer') }}</span>
      </div>

    </section>

    <!-- ABOUT -->
    <section id="ueber-uns" class="about-section">
      <div class="about-container">

        <!-- TEAM INTRO -->
        <div class="about-hero">

          <div class="about-hero-copy">
            <span class="about-label">
              {{ t('home.about.eyebrow') }}
            </span>

            <h2>
              {{ t('home.about.title') }}
              <span>{{ t('home.about.titleAccent') }}</span>
            </h2>

            <p class="about-intro-text">
              {{ t('home.about.intro') }}
            </p>

            <a href="#about-bereiche" class="about-link">
              {{ t('home.about.link') }}
              <span aria-hidden="true">↗</span>
            </a>

            <div class="about-team-note">
              <span class="about-team-symbol" aria-hidden="true">
                ✳
              </span>

              <div>
                <strong>HA26B · BBS I LÜNEBURG</strong>
                <span>Eine Klasse. Ein Unternehmen. Viele Ideen.</span>
              </div>
            </div>
          </div>

          <div class="about-hero-visual">
            <div class="about-photo-frame">
              <img
                src="/images/ha26b_image.jpeg"
                :alt="t('home.about.photoAlt')"
                loading="lazy"
                decoding="async"
              />

              <div
                class="about-photo-overlay"
                aria-hidden="true"
              ></div>

              <div class="about-photo-caption">
                <span>UNSER TEAM</span>
                <strong>{{ t('home.about.photoCaption') }}</strong>
              </div>
            </div>

            <span class="about-photo-sticker" aria-hidden="true">
              P&B
            </span>

            <span class="about-photo-star" aria-hidden="true">
              ✳
            </span>

            <span class="about-photo-dot" aria-hidden="true"></span>
          </div>

        </div>

        <!-- FACTS -->
        <div class="about-facts">

          <div class="about-fact">
            <span class="about-fact-number">01</span>

            <div>
              <strong>{{ t('home.about.facts.firstTitle') }}</strong>
              <p>{{ t('home.about.facts.firstText') }}</p>
            </div>
          </div>

          <div class="about-fact">
            <span class="about-fact-number">02</span>

            <div>
              <strong>{{ t('home.about.facts.secondTitle') }}</strong>
              <p>{{ t('home.about.facts.secondText') }}</p>
            </div>
          </div>

          <div class="about-fact">
            <span class="about-fact-number">03</span>

            <div>
              <strong>{{ t('home.about.facts.thirdTitle') }}</strong>
              <p>{{ t('home.about.facts.thirdText') }}</p>
            </div>
          </div>

        </div>

        <!-- OUR STORY -->
        <div class="about-story">

          <div class="about-story-heading">
            <span class="about-label">
              {{ t('home.about.storyLabel') }}
            </span>

            <span class="about-story-star" aria-hidden="true">
              ✳
            </span>
          </div>

          <div class="about-story-content">
            <h3>
              {{ t('home.about.storyTitle') }}
              <span>{{ t('home.about.storyTitleAccent') }}</span>
            </h3>

            <div class="about-story-text">
              <p>{{ t('home.about.storyText1') }}</p>
              <p>{{ t('home.about.storyText2') }}</p>
            </div>
          </div>

        </div>

        <!-- BUSINESS AREAS -->
        <div id="about-bereiche" class="about-areas">

          <div class="about-areas-heading">
            <div>
              <span class="about-label">
                {{ t('home.about.areasLabel') }}
              </span>

              <h3>
                {{ t('home.about.areasTitle') }}
                <span>{{ t('home.about.areasTitleAccent') }}</span>
              </h3>
            </div>

            <p>{{ t('home.about.areasIntro') }}</p>
          </div>

          <div class="about-area-grid">

            <!-- PRINT -->
            <article class="about-area-card print-area">
              <div class="area-top">
                <span>01 / PRINT</span>
                <span class="area-symbol" aria-hidden="true">✳</span>
              </div>

              <div class="area-copy">
                <h4>{{ t('home.about.printTitle') }}<span>.</span></h4>
                <span>{{ t('home.about.printSubtitle') }}</span>
                <p>{{ t('home.about.printDescription') }}</p>
              </div>
            </article>

            <!-- BITE -->
            <article class="about-area-card bite-area">
              <div class="area-top">
                <span>02 / BITE</span>
                <span class="area-symbol" aria-hidden="true">✳</span>
              </div>

              <div class="area-copy">
                <h4>{{ t('home.about.biteTitle') }}<span>.</span></h4>
                <span>{{ t('home.about.biteSubtitle') }}</span>
                <p>{{ t('home.about.biteDescription') }}</p>
              </div>
            </article>

            <!-- HANDWERK -->
            <article class="about-area-card craft-area">
              <div class="area-top">
                <span>03 / HANDWERK</span>
                <span class="area-symbol" aria-hidden="true">✳</span>
              </div>

              <div class="area-copy">
                <h4>{{ t('home.about.craftTitle') }}<span>.</span></h4>
                <span>{{ t('home.about.craftSubtitle') }}</span>
                <p>{{ t('home.about.craftDescription') }}</p>
              </div>
            </article>

          </div>
        </div>

        <!-- CLOSING -->
        <div class="about-closing">

          <span class="closing-decoration" aria-hidden="true">
            P&B
          </span>

          <div class="about-closing-copy">
            <span class="about-label">
              {{ t('home.about.closingLabel') }}
            </span>

            <h3>
              {{ t('home.about.closingTitle') }}
              <span>{{ t('home.about.closingTitleAccent') }}</span>
            </h3>

            <p>{{ t('home.about.closingText') }}</p>
          </div>

          <a href="#kontakt" class="about-closing-link">
            {{ t('home.about.closingLink') }}
            <span aria-hidden="true">↗</span>
          </a>

        </div>

      </div>
    </section>

    <!-- CONTACT -->
    <section id="kontakt" class="contact-section">
      <div class="contact-content">

        <!-- LEFT SIDE -->
        <div class="contact-copy">
          <span class="contact-label">
            {{ t('home.contact.eyebrow') }}
          </span>

          <h2>
            {{ t('home.contact.title') }}
            <span>{{ t('home.contact.titleAccent') }}</span>
          </h2>

          <p class="contact-description">
            {{ t('home.contact.description') }}
          </p>

          <div class="contact-note">
            <span class="contact-note-symbol" aria-hidden="true">
              ✳
            </span>

            <p>{{ t('home.contact.note') }}</p>
          </div>
        </div>

        <!-- CONTACT FORM -->
        <form
          class="contact-form"
          @submit.prevent="handleContactSubmit"
        >

          <div class="form-row">

            <div class="form-group">
              <label for="contact-firstname">
                {{ t('home.contact.firstName') }} *
              </label>

              <input
                id="contact-firstname"
                v-model.trim="contactForm.firstName"
                type="text"
                name="firstName"
                :placeholder="t('home.contact.firstNamePlaceholder')"
                autocomplete="given-name"
                maxlength="100"
                required
              />
            </div>

            <div class="form-group">
              <label for="contact-lastname">
                {{ t('home.contact.lastName') }} *
              </label>

              <input
                id="contact-lastname"
                v-model.trim="contactForm.lastName"
                type="text"
                name="lastName"
                :placeholder="t('home.contact.lastNamePlaceholder')"
                autocomplete="family-name"
                maxlength="100"
                required
              />
            </div>

          </div>

          <div class="form-group">
            <label for="contact-email">
              {{ t('home.contact.email') }} *
            </label>

            <input
              id="contact-email"
              v-model.trim="contactForm.email"
              type="email"
              name="email"
              :placeholder="t('home.contact.emailPlaceholder')"
              autocomplete="email"
              maxlength="254"
              required
            />
          </div>

          <div class="form-group">
            <label for="contact-subject">
              {{ t('home.contact.subject') }} *
            </label>

            <input
              id="contact-subject"
              v-model.trim="contactForm.subject"
              type="text"
              name="subject"
              :placeholder="t('home.contact.subjectPlaceholder')"
              maxlength="150"
              required
            />
          </div>

          <div class="form-group">
            <label for="contact-message">
              {{ t('home.contact.message') }} *
            </label>

            <textarea
              id="contact-message"
              v-model.trim="contactForm.message"
              name="message"
              :placeholder="t('home.contact.messagePlaceholder')"
              maxlength="5000"
              required
            ></textarea>
          </div>

          <p class="contact-privacy">
            {{ t('home.contact.privacy') }}
          </p>

          <button
            type="submit"
            class="contact-submit"
          >
            <span>{{ t('home.contact.submit') }}</span>
            <span aria-hidden="true">↗</span>
          </button>

          <p
            v-if="contactFeedback"
            class="contact-feedback"
            :class="`feedback-${contactFeedbackType}`"
            role="status"
            aria-live="polite"
          >
            {{ contactFeedback }}
          </p>

        </form>
      </div>
    </section>

  </main>
</template>

<style scoped src="../assets/css/home/home.css"></style>
<style scoped src="../assets/css/home/hero.css"></style>
<style scoped src="../assets/css/home/products.css"></style>
<style scoped src="../assets/css/home/sustainability.css"></style>
<style scoped src="../assets/css/home/events.css"></style>
<style scoped src="../assets/css/home/about.css"></style>
<style scoped src="../assets/css/home/contact.css"></style>
