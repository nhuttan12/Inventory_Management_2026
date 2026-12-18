import type { ReactNode } from 'react'
import { LibText } from '../LibText/LibText'

export type LibTableColumn<T> = { key: string; title: string; render: (row: T) => ReactNode }
type LibTableProps<T> = { columns: LibTableColumn<T>[]; rows: T[]; getRowKey: (row: T) => string; emptyMessage?: string; ariaLabel: string }

export function LibTable<T>({ columns, rows, getRowKey, emptyMessage = 'Không tìm thấy kết quả phù hợp.', ariaLabel }: LibTableProps<T>) {
  if (!rows.length) return <LibText as="p" role="status" className="px-5 py-12 text-center text-sm text-[#858797]">{emptyMessage}</LibText>
  return <div className="w-full overflow-x-auto" role="region" aria-label={ariaLabel} tabIndex={0}>
    <table className="w-full min-w-[600px] border-collapse text-left">
      <thead className="bg-[#fafafd]"><tr>{columns.map((column) => <th key={column.key} scope="col" className="px-5 py-3 text-[11px] font-semibold text-[#858797]">{column.title}</th>)}</tr></thead>
      <tbody className="divide-y divide-[#f0f0f4]">{rows.map((row) => <tr key={getRowKey(row)} className="hover:bg-[#fafafd]">{columns.map((column) => <td key={column.key} className="px-5 py-4 align-middle text-xs text-[#555765]">{column.render(row)}</td>)}</tr>)}</tbody>
    </table>
  </div>
}
