<script setup lang="ts">
import { nextTick, ref, useId } from 'vue'
import { Check, X } from '@lucide/vue'
import BaseButton from '@/components/base/BaseButton.vue'
import BaseIcon from '@/components/base/BaseIcon.vue'
import QuizDepthGauge from './QuizDepthGauge.vue'
import { resultMessage, useQuiz } from './useQuiz'
import { WATER_QUIZ } from './waterQuiz'

/**
 * The water quiz (Lastenheft item 6): one question at a time; clicking an answer shows the solution
 * with a short explanation right away. Progress sinks as a buoy on the depth gauge. Shown in a
 * full-screen BaseModal from the front page.
 */
const quiz = useQuiz(WATER_QUIZ)
const { state } = quiz
const total = WATER_QUIZ.length
const keys = ['A', 'B', 'C', 'D']
const groupName = useId()

const root = ref<HTMLElement | null>(null)

/** Moves focus after the content changed, so keyboard and screen reader users stay in place */
async function focus(selector: string) {
  await nextTick()
  root.value?.querySelector<HTMLElement>(selector)?.focus()
}

/** Buttons, not radios: arrow keys in a radio group would already pick (and lock) an answer */
function answer(option: number) {
  quiz.pick(option)
  focus('.water-quiz__next')
}

function next() {
  quiz.next()
  focus(state.finished ? '.water-quiz__result-title' : '.water-quiz__question')
}

function previous() {
  quiz.previous()
  focus('.water-quiz__question')
}

function goTo(i: number) {
  quiz.goTo(i)
  focus('.water-quiz__question')
}

function restart() {
  quiz.restart()
  focus('.water-quiz__question')
}

/** After answering: this option is the correct answer */
function isRightOption(option: number) {
  return state.checked[state.index]! && option === quiz.current.value.correct
}

/** After answering: this option was picked, but is wrong */
function isWrongPick(option: number) {
  return state.checked[state.index]! && option !== quiz.current.value.correct && state.picks[state.index] === option
}

/** After answering: neither the correct answer nor the pick */
function isOtherOption(option: number) {
  return state.checked[state.index]! && !isRightOption(option) && !isWrongPick(option)
}
</script>

<template>
  <div ref="root" class="water-quiz">
    <div class="water-quiz__intro">
      <p>
        20 Fragen rund ums Wasser. Wähle eine Antwort, dann erscheint sofort die Lösung mit einer
        kurzen Erklärung.
      </p>
      <p class="water-quiz__score" aria-live="polite">
        <strong>{{ quiz.score.value }}</strong> / {{ quiz.answeredCount.value }} richtig
      </p>
    </div>

    <div class="water-quiz__stage">
      <QuizDepthGauge :progress="quiz.progress.value" />

      <!-- Question -->
      <div v-if="!state.finished" class="water-quiz__card">
        <p class="water-quiz__meta">
          <span>Frage {{ state.index + 1 }} von {{ total }}</span>
          <span>{{ quiz.current.value.topic }}</span>
        </p>

        <h3 :id="`${groupName}-question`" class="water-quiz__question" tabindex="-1">
          {{ quiz.current.value.question }}
        </h3>

        <div class="water-quiz__options" role="group" :aria-labelledby="`${groupName}-question`">
          <button
            v-for="(option, k) in quiz.current.value.options"
            :key="`${state.index}-${k}`"
            type="button"
            class="water-quiz__option"
            :class="{
              'water-quiz__option--correct': isRightOption(k),
              'water-quiz__option--wrong': isWrongPick(k),
              'water-quiz__option--dim': isOtherOption(k),
            }"
            :aria-pressed="state.picks[state.index] === k"
            :disabled="state.checked[state.index]"
            @click="answer(k)"
          >
            <span class="water-quiz__key" aria-hidden="true">{{ keys[k] }}</span>
            <span class="water-quiz__option-text">{{ option }}</span>
            <BaseIcon
              v-if="isRightOption(k)"
              :icon="Check"
              label="richtige Antwort"
              class="water-quiz__mark"
            />
            <BaseIcon
              v-else-if="isWrongPick(k)"
              :icon="X"
              label="deine Antwort, falsch"
              class="water-quiz__mark"
            />
          </button>
        </div>

        <div v-if="state.checked[state.index]" class="water-quiz__feedback" role="status">
          <p class="water-quiz__verdict">
            {{ quiz.isCorrect(state.index) ? 'Richtig!' : 'Leider daneben.' }}
          </p>
          <p>
            <strong>
              Lösung: {{ keys[quiz.current.value.correct] }},
              {{ quiz.current.value.options[quiz.current.value.correct] }}.
            </strong>
            {{ quiz.current.value.explanation }}
          </p>
        </div>

        <div class="water-quiz__actions">
          <BaseButton
            v-if="state.checked[state.index]"
            variant="primary"
            class="water-quiz__next"
            @click="next"
          >
            {{ quiz.nextIsResult.value ? 'Auswertung ansehen' : 'Nächste Frage' }}
          </BaseButton>
          <BaseButton v-if="state.index > 0" variant="secondary" @click="previous">Zurück</BaseButton>
        </div>

        <nav class="water-quiz__dots" aria-label="Zu Frage springen">
          <button
            v-for="(question, i) in WATER_QUIZ"
            :key="question.question"
            type="button"
            class="water-quiz__dot tap-target"
            :class="{
              'water-quiz__dot--right': quiz.isCorrect(i),
              'water-quiz__dot--wrong': state.checked[i] && !quiz.isCorrect(i),
            }"
            :aria-label="`Frage ${i + 1}${state.checked[i] ? (quiz.isCorrect(i) ? ', richtig' : ', falsch') : ''}`"
            :aria-current="i === state.index ? 'step' : undefined"
            @click="goTo(i)"
          >
            {{ i + 1 }}
          </button>
        </nav>
      </div>

      <!-- Result -->
      <div v-else class="water-quiz__card">
        <p class="water-quiz__meta"><span>Auswertung</span></p>
        <p class="water-quiz__total">
          {{ quiz.score.value }}<span> / {{ total }}</span>
        </p>
        <h3 class="water-quiz__result-title" tabindex="-1">{{ resultMessage(quiz.score.value, total) }}</h3>
        <p v-if="quiz.answeredCount.value < total">
          {{ total - quiz.answeredCount.value }} von {{ total }} Fragen hast du noch nicht beantwortet.
        </p>

        <ol class="water-quiz__review">
          <li v-for="(question, i) in WATER_QUIZ" :key="i">
            <details>
              <summary>
                <span class="water-quiz__review-mark">
                  <BaseIcon v-if="quiz.isCorrect(i)" :icon="Check" label="richtig" />
                  <BaseIcon v-else-if="state.checked[i]" :icon="X" label="falsch" />
                  <span v-else class="sr-only">nicht beantwortet</span>
                </span>
                <span>{{ i + 1 }}. {{ question.question }}</span>
              </summary>
              <div class="water-quiz__review-body">
                <template v-if="state.checked[i]">
                  <p v-if="!quiz.isCorrect(i)">Deine Antwort: {{ question.options[state.picks[i]!] }}</p>
                  <p><strong>Lösung: {{ question.options[question.correct] }}</strong></p>
                  <p>{{ question.explanation }}</p>
                </template>
                <BaseButton v-else variant="secondary" size="sm" @click="goTo(i)">Frage öffnen</BaseButton>
              </div>
            </details>
          </li>
        </ol>

        <div class="water-quiz__actions">
          <BaseButton variant="primary" @click="restart">Quiz neu starten</BaseButton>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.water-quiz {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
  color: var(--color-ink);
}

.water-quiz__intro {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: var(--space-sm) var(--space-md);
}

.water-quiz__intro > p:first-child {
  max-width: 36rem;
}

.water-quiz__score {
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

/* Body font: Georgia's old-style digits make the 0 look like an o */
.water-quiz__score strong {
  font-size: var(--text-lg);
}

/* Phones: gauge above the card; from 48rem beside it */
.water-quiz__stage {
  display: grid;
  gap: var(--space-md);
  align-items: start;
}

@media (min-width: 48rem) {
  .water-quiz__stage {
    grid-template-columns: auto minmax(0, 1fr);
    gap: var(--space-lg);
  }
}

.water-quiz__card {
  display: flex;
  flex-direction: column;
  gap: var(--space-md);
  min-width: 0;
  padding: var(--space-md);
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
}

@media (min-width: 48rem) {
  .water-quiz__card {
    padding: var(--space-lg);
  }
}

.water-quiz__meta {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  gap: var(--space-xs) var(--space-sm);
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  letter-spacing: var(--tracking-label);
  text-transform: uppercase;
}

.water-quiz__question,
.water-quiz__result-title {
  font-size: var(--text-lg);
  text-wrap: balance;
}

.water-quiz__question:focus,
.water-quiz__result-title:focus {
  outline: none;
}

/* Answers */
.water-quiz__options {
  display: grid;
  gap: var(--space-sm);
}

.water-quiz__option {
  position: relative;
  display: flex;
  align-items: center;
  gap: var(--space-sm);
  min-height: var(--tap-min);
  padding: var(--space-xs) var(--space-sm);
  border: var(--border);
  border-radius: var(--radius-md);
  background: var(--color-white);
  color: inherit;
  font: inherit;
  text-align: left;
  cursor: pointer;
  transition:
    background-color var(--duration-fast) var(--ease-out),
    opacity var(--duration-fast) var(--ease-out);
}

@media (hover: hover) {
  .water-quiz__option:hover:not(:disabled) {
    background: var(--color-cream);
  }
}

.water-quiz__key {
  display: grid;
  flex-shrink: 0;
  place-items: center;
  width: 2rem;
  height: 2rem;
  border: var(--border);
  border-radius: 50%;
  font-size: var(--text-sm);
  font-weight: var(--weight-bold);
}

.water-quiz__option-text {
  flex: 1;
}

.water-quiz__mark {
  flex-shrink: 0;
}

.water-quiz__option:disabled {
  cursor: default;
}

.water-quiz__option--correct {
  border-width: 3px;
  background: var(--color-cream);
}

.water-quiz__option--correct .water-quiz__key {
  background: var(--color-blue);
  color: var(--color-white);
}

.water-quiz__option--wrong {
  border-color: var(--color-error);
  color: var(--color-error);
}

.water-quiz__option--wrong .water-quiz__key {
  border-color: var(--color-error);
  background: var(--color-error);
  color: var(--color-white);
}

.water-quiz__option--dim {
  opacity: 0.6;
}

/* Solution */
.water-quiz__feedback {
  display: flex;
  flex-direction: column;
  gap: var(--space-xs);
  padding: var(--space-sm) var(--space-md);
  border-radius: var(--radius-md);
  background: var(--color-cream);
}

.water-quiz__verdict {
  font-family: var(--font-display), serif;
  font-size: var(--text-lg);
  font-weight: var(--weight-heading);
}

.water-quiz__actions {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-sm);
}

/* Jump to a question */
.water-quiz__dots {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-xs);
}

.water-quiz__dot {
  display: grid;
  place-items: center;
  width: 2rem;
  height: 2rem;
  padding: 0;
  border: var(--border);
  border-radius: 50%;
  background: var(--color-white);
  color: var(--color-ink);
  font: inherit;
  font-size: var(--text-xs);
  font-weight: var(--weight-bold);
  font-variant-numeric: tabular-nums;
  cursor: pointer;
}

.water-quiz__dot--right {
  background: var(--color-blue);
  color: var(--color-white);
}

.water-quiz__dot--wrong {
  border-color: var(--color-error);
  background: var(--color-error);
  color: var(--color-white);
}

.water-quiz__dot[aria-current='step'] {
  outline: 3px solid var(--color-terracotta);
  outline-offset: 2px;
}

/* Result */
/* Body font for the digits, see the score above */
.water-quiz__total {
  font-size: var(--text-2xl);
  font-weight: var(--weight-heading);
  font-variant-numeric: tabular-nums;
  line-height: 1;
}

.water-quiz__total span {
  font-size: var(--text-lg);
}

.water-quiz__review {
  display: grid;
  gap: var(--space-xs);
  margin: 0;
  padding: 0;
  list-style: none;
}

.water-quiz__review details {
  border-bottom: 1px solid var(--color-grey);
}

.water-quiz__review summary {
  display: flex;
  align-items: center;
  gap: var(--space-sm);
  min-height: var(--tap-min);
  cursor: pointer;
}

.water-quiz__review-mark {
  display: grid;
  flex-shrink: 0;
  place-items: center;
  width: 1.5rem;
}

.water-quiz__review-body {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--space-xs);
  padding: 0 0 var(--space-sm) calc(1.5rem + var(--space-sm));
  font-size: var(--text-sm);
}
</style>
