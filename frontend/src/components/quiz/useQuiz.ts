import { computed, reactive } from 'vue'
import type { QuizQuestion } from './waterQuiz'

/**
 * State of a multiple choice quiz: picking an answer checks it right away (the solution shows and
 * the answer is locked), then move on. Questions can be visited in any order.
 */
export function useQuiz(questions: readonly QuizQuestion[]) {
  const state = reactive({
    index: 0,
    /** Picked answer per question, null while unanswered */
    picks: questions.map((): number | null => null),
    /** Whether a question was answered (locks it and shows the solution) */
    checked: questions.map(() => false),
    /** The result screen is shown */
    finished: false,
  })

  const current = computed(() => questions[state.index]!)
  const isCorrect = (i: number) => state.checked[i]! && state.picks[i] === questions[i]!.correct
  const score = computed(() => questions.filter((_, i) => isCorrect(i)).length)
  const answeredCount = computed(() => state.checked.filter(Boolean).length)
  /** 0 at the start, 1 when every question is answered or the result is shown */
  const progress = computed(() => (state.finished ? 1 : answeredCount.value / questions.length))
  /** After answering: no unanswered question left after this one, so "next" shows the result */
  const nextIsResult = computed(() => !questions.some((_, i) => i > state.index && !state.checked[i]))

  /** Answers the current question; the first pick counts */
  function pick(option: number) {
    if (state.checked[state.index]) return
    state.picks[state.index] = option
    state.checked[state.index] = true
  }

  /** The next unanswered question after the current one, otherwise the result */
  function next() {
    const open = questions.findIndex((_, i) => i > state.index && !state.checked[i])
    if (open >= 0) state.index = open
    else state.finished = true
  }

  function previous() {
    state.index = Math.max(0, state.index - 1)
  }

  function goTo(i: number) {
    state.finished = false
    state.index = i
  }

  function restart() {
    state.index = 0
    state.picks.fill(null)
    state.checked.fill(false)
    state.finished = false
  }

  return {
    state,
    current,
    isCorrect,
    score,
    answeredCount,
    progress,
    nextIsResult,
    pick,
    next,
    previous,
    goTo,
    restart,
  }
}

/** Depth of the deepest point of the ocean (Challenger Deep) in metres; the gauge ends there */
export const MAX_DEPTH = 10_994

/** Ocean zone at a depth in metres (soft hyphens so the long words can break in the narrow gauge) */
export function depthZone(metres: number): string {
  if (metres < 200) return 'Sonnenlicht\u00adzone'
  if (metres < 1000) return 'Dämmerungs\u00adzone'
  if (metres < 4000) return 'Mitternachts\u00adzone'
  if (metres < 6000) return 'Tiefsee\u00adebene'
  return 'Hadal\u00adzone'
}

/** Closing line of the result, by score (same thresholds as the original quiz, out of 20) */
export function resultMessage(score: number, total: number): string {
  const share = score / total
  if (share >= 0.85) return 'Tiefseeprofi! Du kennst dich mit Wasser richtig gut aus.'
  if (share >= 0.55) return 'Gut getaucht! Ein paar Fragen lohnen sich zum Nachlesen.'
  return 'Da geht noch was. Lies die Lösungen nach und versuch es noch einmal.'
}
