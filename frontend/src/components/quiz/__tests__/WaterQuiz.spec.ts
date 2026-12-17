import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import WaterQuiz from '../WaterQuiz.vue'
import { WATER_QUIZ } from '../waterQuiz'

const first = WATER_QUIZ[0]!
const wrong = (first.correct + 1) % 4

function buttonByText(wrapper: ReturnType<typeof mount>, text: string) {
  return wrapper.findAll('button').find((b) => b.text().includes(text))!
}

describe('WaterQuiz', () => {
  it('shows the first question with four answers and no solution yet', () => {
    const wrapper = mount(WaterQuiz, { attachTo: document.body })
    expect(wrapper.text()).toContain(first.question)
    expect(wrapper.findAll('.water-quiz__option')).toHaveLength(4)
    expect(wrapper.text()).not.toContain(first.explanation)
    expect(wrapper.text()).not.toContain('Nächste Frage')
    wrapper.unmount()
  })

  it('shows the solution right after clicking a wrong answer and locks the answers', async () => {
    const wrapper = mount(WaterQuiz, { attachTo: document.body })
    await wrapper.findAll('.water-quiz__option')[wrong]!.trigger('click')

    expect(wrapper.text()).toContain('Leider daneben.')
    expect(wrapper.text()).toContain(first.explanation)
    expect(wrapper.findAll('.water-quiz__option').every((b) => b.attributes('disabled') !== undefined)).toBe(true)
    expect(wrapper.find('.water-quiz__option--wrong').exists()).toBe(true)
    expect(wrapper.get('.water-quiz__option--correct').text()).toContain(first.options[first.correct])
    expect(wrapper.get('.water-quiz__score').text()).toContain('0 / 1 richtig')
    wrapper.unmount()
  })

  it('moves on to the next question and sinks the gauge', async () => {
    const wrapper = mount(WaterQuiz, { attachTo: document.body })
    await wrapper.findAll('.water-quiz__option')[first.correct]!.trigger('click')
    expect(wrapper.text()).toContain('Richtig!')

    await buttonByText(wrapper, 'Nächste Frage').trigger('click')
    expect(wrapper.text()).toContain(WATER_QUIZ[1]!.question)
    expect(wrapper.text()).toContain('Frage 2 von 20')
    // 1 of 20 answered: 10,994 m / 20, rounded
    expect(wrapper.get('.depth-gauge__depth').text()).toBe('550 m')
    wrapper.unmount()
  })

  it('jumps to a question with the dots and shows the result after the last one', async () => {
    const wrapper = mount(WaterQuiz, { attachTo: document.body })
    await wrapper.get('[aria-label="Frage 20"]').trigger('click')
    const last = WATER_QUIZ[19]!
    expect(wrapper.text()).toContain(last.question)

    await wrapper.findAll('.water-quiz__option')[last.correct]!.trigger('click')
    await buttonByText(wrapper, 'Auswertung ansehen').trigger('click')

    expect(wrapper.get('.water-quiz__total').text()).toBe('1 / 20')
    expect(wrapper.text()).toContain('19 von 20 Fragen hast du noch nicht beantwortet.')

    await buttonByText(wrapper, 'Quiz neu starten').trigger('click')
    expect(wrapper.text()).toContain(first.question)
    wrapper.unmount()
  })
})
