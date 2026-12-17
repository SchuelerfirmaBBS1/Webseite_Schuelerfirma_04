import { describe, expect, it } from 'vitest'
import { depthZone, resultMessage, useQuiz } from '../useQuiz'
import { WATER_QUIZ, type QuizQuestion } from '../waterQuiz'

const questions: QuizQuestion[] = [0, 1, 2].map((n) => ({
  question: `Frage ${n}`,
  topic: 'Test',
  options: ['a', 'b', 'c', 'd'],
  correct: n,
  explanation: `Weil ${n}`,
}))

describe('useQuiz', () => {
  it('answers on the first pick and then locks it', () => {
    const quiz = useQuiz(questions)
    expect(quiz.state.checked[0]).toBe(false)

    quiz.pick(1)
    expect(quiz.state.checked[0]).toBe(true)
    expect(quiz.isCorrect(0)).toBe(false)

    quiz.pick(0)
    expect(quiz.state.picks[0]).toBe(1)
  })

  it('counts the score and the progress over checked answers', () => {
    const quiz = useQuiz(questions)
    quiz.pick(0)
    expect(quiz.score.value).toBe(1)
    expect(quiz.answeredCount.value).toBe(1)
    expect(quiz.progress.value).toBeCloseTo(1 / 3)
  })

  it('goes to the next unanswered question and shows the result when none is left', () => {
    const quiz = useQuiz(questions)
    quiz.goTo(1)
    quiz.pick(1)
    quiz.goTo(0)
    quiz.pick(0)
    quiz.next()
    expect(quiz.state.index).toBe(2)

    quiz.pick(0)
    expect(quiz.nextIsResult.value).toBe(true)
    quiz.next()
    expect(quiz.state.finished).toBe(true)
    expect(quiz.progress.value).toBe(1)
  })

  it('starts over with restart', () => {
    const quiz = useQuiz(questions)
    quiz.pick(0)
    quiz.next()
    quiz.restart()
    expect(quiz.state.index).toBe(0)
    expect(quiz.state.picks).toEqual([null, null, null])
    expect(quiz.state.checked).toEqual([false, false, false])
    expect(quiz.score.value).toBe(0)
  })
})

describe('quiz texts', () => {
  it('names the ocean zone by depth', () => {
    expect(depthZone(0)).toBe('Sonnenlicht\u00adzone')
    expect(depthZone(10_994)).toBe('Hadal\u00adzone')
  })

  it('picks the closing line by share of right answers', () => {
    expect(resultMessage(17, 20)).toMatch(/Tiefseeprofi/)
    expect(resultMessage(11, 20)).toMatch(/Gut getaucht/)
    expect(resultMessage(10, 20)).toMatch(/Da geht noch was/)
  })
})

describe('water quiz data', () => {
  it('has 20 questions with four answers and a valid solution each', () => {
    expect(WATER_QUIZ).toHaveLength(20)
    for (const question of WATER_QUIZ) {
      expect(question.options).toHaveLength(4)
      expect(question.correct).toBeGreaterThanOrEqual(0)
      expect(question.correct).toBeLessThan(4)
      expect(question.explanation).not.toBe('')
    }
  })
})
