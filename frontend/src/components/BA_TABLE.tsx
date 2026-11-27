import { isValidElement } from 'react'
import type { Key, ReactNode } from 'react'
import { t } from '../shared/i18n'

interface StyledCell {
  content: ReactNode
  className?: string
}
// A cell is any text/element, or { content, className } to style that cell.
export type TableCell = ReactNode | StyledCell

export interface TableRow {
  key?: Key
  className?: string
  cells: TableCell[]
}

interface Props {
  head?: string[] // omit for a table without a header row
  rows: TableRow[]
  empty?: string
  className?: string
  bare?: boolean // true = no surrounding panel
}

const isStyled = (cell: TableCell): cell is StyledCell =>
  typeof cell === 'object' && cell !== null && !isValidElement(cell) && !Array.isArray(cell) && 'content' in cell

export default function BA_TABLE({ head, rows, empty = t('nothingYet'), className = '', bare = false }: Props) {
  const columns = head?.length || rows[0]?.cells.length || 1
  const table = (
    <table className={className}>
      {head && (
        <thead>
          <tr>
            {head.map((h, i) => (
              <th key={i}>{h}</th>
            ))}
          </tr>
        </thead>
      )}
      <tbody>
        {rows.map((row, r) => (
          <tr key={row.key ?? r} className={row.className || ''}>
            {row.cells.map((cell, c) =>
              isStyled(cell) ? (
                <td key={c} className={cell.className}>
                  {cell.content}
                </td>
              ) : (
                <td key={c}>{cell}</td>
              ),
            )}
          </tr>
        ))}
        {!rows.length && (
          <tr>
            <td colSpan={columns} className="empty">
              {empty}
            </td>
          </tr>
        )}
      </tbody>
    </table>
  )
  return bare ? table : <div className="table-wrap">{table}</div>
}
