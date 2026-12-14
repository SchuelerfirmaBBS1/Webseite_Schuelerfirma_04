<script setup lang="ts" generic="Row">
/**
 * Data table for lists in the admin area (users, later events and contact requests).
 * A real <table> from 48rem own width; narrower, every row becomes a stacked card with
 * the column label in front of each value (container query, so it reacts to its own space).
 * Cells: slot `cell-<key>` with `{ row }`, otherwise the row's property `key` as text.
 */
export interface TableColumn {
  /** Property of the row and name of the slot (`cell-<key>`) */
  key: string
  label: string
  /** Hide the header text visually (still read by screen readers), e.g. for an actions column */
  hideLabel?: boolean
  /** end: right-aligned on wide screens, e.g. buttons and numbers */
  align?: 'start' | 'end'
}

const props = defineProps<{
  columns: TableColumn[]
  rows: Row[]
  /** Stable key of a row, e.g. its id */
  rowKey: (row: Row) => string | number
  /** Describes the table for screen readers (visually hidden) */
  caption: string
}>()

defineSlots<
  Record<`cell-${string}`, (props: { row: Row }) => unknown> & { empty?: () => unknown }
>()

function cellText(row: Row, key: string): string {
  const value = (row as Record<string, unknown>)[key]
  return value === null || value === undefined ? '' : String(value)
}

const hasRows = () => props.rows.length > 0
</script>

<template>
  <div class="base-table">
    <!-- Explicit roles keep the table semantics when the narrow layout switches to display:block
         (Safari drops them otherwise) -->
    <!-- The frame carries the rounded blue outline: a collapsed table cannot round its border,
         and its row lines would be drawn across the outline -->
    <div v-if="hasRows()" class="base-table__frame">
      <table class="base-table__table" role="table">
        <caption class="sr-only">{{ caption }}</caption>
        <thead class="base-table__head" role="rowgroup">
          <tr role="row">
            <th
              v-for="column in columns"
              :key="column.key"
              scope="col"
              role="columnheader"
              class="base-table__th"
              :class="{ 'base-table__cell--end': column.align === 'end' }"
            >
              <span :class="{ 'sr-only': column.hideLabel }">{{ column.label }}</span>
            </th>
          </tr>
        </thead>
        <tbody role="rowgroup">
          <tr v-for="row in rows" :key="rowKey(row)" class="base-table__row" role="row">
            <td
              v-for="column in columns"
              :key="column.key"
              role="cell"
              class="base-table__td"
              :class="{ 'base-table__cell--end': column.align === 'end' }"
              :data-label="column.hideLabel ? undefined : column.label"
            >
              <!-- One wrapper, so the narrow grid keeps label and value side by side -->
              <span class="base-table__value">
                <slot :name="`cell-${column.key}`" :row="row">{{ cellText(row, column.key) }}</slot>
              </span>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <slot v-else name="empty" />
  </div>
</template>

<style scoped>
.base-table {
  container-type: inline-size;
}

.base-table__table {
  width: 100%;
  border-collapse: separate;
  border-spacing: 0;
}

/* Narrow (mobile first): rows are stacked white cards, labels in front of the values */
.base-table__table,
.base-table__table tbody,
.base-table__row,
.base-table__td {
  display: block;
}

.base-table__head {
  /* Same as .sr-only: the header row is read, but the cards show the labels themselves */
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip-path: inset(50%);
  white-space: nowrap;
}

.base-table__table tbody {
  display: flex;
  flex-direction: column;
  gap: var(--space-sm);
}

.base-table__row {
  padding: var(--space-sm) var(--space-md);
  border: var(--border);
  border-radius: var(--radius-organic);
  background: var(--color-white);
}

.base-table__td {
  display: grid;
  grid-template-columns: minmax(7rem, 35%) 1fr;
  gap: var(--space-sm);
  padding: var(--space-xs) 0;
  color: var(--color-ink);
  font-size: var(--text-sm);
  overflow-wrap: anywhere;
}

.base-table__td::before {
  content: attr(data-label);
  font-weight: var(--weight-bold);
}

/* Cells without label (actions) use the full width */
.base-table__td:not([data-label]) {
  display: block;
  padding-top: var(--space-sm);
}

/* Wide: a real table on a white card */
@container (min-width: 48rem) {
  .base-table__frame {
    overflow: hidden;
    border: var(--border);
    border-radius: var(--radius-organic);
    background: var(--color-white);
  }

  .base-table__table {
    display: table;
  }

  .base-table__head {
    position: static;
    display: table-header-group;
    width: auto;
    height: auto;
    overflow: visible;
    clip-path: none;
    white-space: normal;
  }

  .base-table__table tbody {
    display: table-row-group;
  }

  .base-table__row {
    display: table-row;
    padding: 0;
    border: none;
    border-radius: 0;
  }

  .base-table__th,
  .base-table__td {
    display: table-cell;
    padding: var(--space-sm) var(--space-md);
    text-align: left;
    vertical-align: middle;
  }

  .base-table__th {
    border-bottom: var(--border);
    background: var(--color-cream);
    color: var(--color-ink);
    font-size: var(--text-xs);
    font-weight: var(--weight-bold);
    letter-spacing: var(--tracking-label);
    text-transform: uppercase;
    white-space: nowrap;
  }

  .base-table__td::before {
    content: none;
  }

  .base-table__row + .base-table__row .base-table__td {
    border-top: var(--border-width) solid var(--color-cream);
  }

  /* Only break words that do not fit at all (long e-mail addresses), never in the middle */
  .base-table__td {
    overflow-wrap: break-word;
  }

  /* Actions keep their buttons on one line */
  .base-table__cell--end {
    text-align: right;
    white-space: nowrap;
  }

  .base-table__td:not([data-label]) {
    display: table-cell;
    padding-top: var(--space-sm);
  }
}
</style>
