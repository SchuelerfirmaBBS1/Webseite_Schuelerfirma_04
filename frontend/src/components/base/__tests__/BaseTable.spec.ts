import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import BaseTable from '../BaseTable.vue'

const columns = [
  { key: 'name', label: 'Name' },
  { key: 'role', label: 'Rolle' },
  { key: 'actions', label: 'Aktionen', hideLabel: true },
]
const rows = [
  { id: 1, name: 'lena', role: 'Admin' },
  { id: 2, name: 'max', role: null },
]

function mountTable(tableRows = rows) {
  return mount(BaseTable, {
    props: { columns, rows: tableRows, rowKey: (row: unknown) => (row as { id: number }).id, caption: 'Benutzer' },
    slots: {
      'cell-actions': '<button type="button">Bearbeiten</button>',
      empty: '<p class="empty">Keine Einträge</p>',
    },
  })
}

describe('BaseTable', () => {
  it('renders a captioned table with one header and one row per entry', () => {
    const wrapper = mountTable()

    expect(wrapper.get('caption').text()).toBe('Benutzer')
    expect(wrapper.findAll('th').map((th) => th.text())).toEqual(['Name', 'Rolle', 'Aktionen'])
    expect(wrapper.findAll('tbody tr')).toHaveLength(2)
  })

  it('shows values as text, empty values as nothing, and slots where given', () => {
    const wrapper = mountTable()
    const cells = wrapper.findAll('tbody tr')[1]!.findAll('td')

    expect(cells[0]!.text()).toBe('max')
    expect(cells[1]!.text()).toBe('')
    expect(cells[2]!.find('button').text()).toBe('Bearbeiten')
  })

  it('labels the cells for the narrow card layout, except hidden ones', () => {
    const cells = mountTable().findAll('tbody tr')[0]!.findAll('td')

    expect(cells.map((cell) => cell.attributes('data-label'))).toEqual(['Name', 'Rolle', undefined])
  })

  it('keeps a hidden header readable for screen readers', () => {
    const header = mountTable().findAll('th')[2]!

    expect(header.find('.sr-only').text()).toBe('Aktionen')
  })

  it('shows the empty slot instead of a table without rows', () => {
    const wrapper = mountTable([])

    expect(wrapper.find('table').exists()).toBe(false)
    expect(wrapper.get('.empty').text()).toBe('Keine Einträge')
  })
})
