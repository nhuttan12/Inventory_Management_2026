import { useId, useState, type ReactNode } from 'react'
import { Icon, type IconName } from '../Icon/Icon'
import { LibText } from '../LibText/LibText'
import { LibInput } from '../LibInput/LibInput'
import { LibTable, type LibTableColumn } from '../LibTable/LibTable'

export type InventoryRow = { id: string; title: string; subtitle: string; cells: { label: string; value: ReactNode }[]; searchText: string }
type InventoryListProps = { title: string; description: string; icon: IconName; searchPlaceholder: string; rows: InventoryRow[]; action?: ReactNode; initialQuery?: string }

export function InventoryList({ title, description, icon, searchPlaceholder, rows, action, initialQuery = '' }: InventoryListProps) {
  const [query, setQuery] = useState(initialQuery)
  const inputId = useId()
  const normalized = query.trim().toLocaleLowerCase('vi')
  const filtered = rows.filter((row) => row.searchText.toLocaleLowerCase('vi').includes(normalized))
  const columns: LibTableColumn<InventoryRow>[] = [
    { key: 'name', title, render: (row) => <div className="flex min-w-0 items-center gap-3"><div className="grid size-10 shrink-0 place-items-center rounded-lg bg-[#f3f2fd] text-[#7771d8]"><Icon name={icon} size={18}/></div><div className="min-w-0"><LibText as="strong" className="block text-[13px] font-semibold text-[#343544]">{row.title}</LibText><LibText as="small" className="mt-1 block text-[11px] text-[#999aa8]">{row.subtitle}</LibText></div></div> },
    ...(rows[0]?.cells ?? []).map((cell, index) => ({ key: cell.label, title: cell.label, render: (row: InventoryRow) => row.cells[index]?.value ?? '—' })),
  ]
  return <section className="mx-auto max-w-[1500px] px-4 pb-10 pt-8 sm:px-8 lg:px-10">
    <div className="mb-8 flex flex-wrap items-start gap-4">
      <div className="grid size-11 shrink-0 place-items-center rounded-xl bg-[#efedfd] text-[#6d67d4]"><Icon name={icon} size={21}/></div>
      <div><LibText as="h1" className="text-2xl font-bold tracking-tight text-[#242535]">{title}</LibText><LibText as="p" className="mt-2 text-[13px] leading-relaxed text-[#858797]">{description}</LibText></div>
      {action && <div className="ml-auto">{action}</div>}
    </div>
    <div className="rounded-xl border border-[#eceef2] bg-white shadow-[0_2px_6px_rgba(25,27,54,0.015)]">
      <div className="flex flex-wrap items-center justify-between gap-4 border-b border-[#f0f0f4] p-5">
        <div><LibText as="h2" className="text-sm font-semibold text-[#343544]">Danh sách {title.toLocaleLowerCase('vi')}</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">{filtered.length} kết quả</LibText></div>
        <div className="w-full sm:w-72"><label htmlFor={inputId} className="sr-only">{searchPlaceholder}</label><LibInput type="search" id={inputId} value={query} onChange={(event) => setQuery(event.target.value)} placeholder={searchPlaceholder}/></div>
      </div>
      <LibTable ariaLabel={`Danh sách ${title.toLocaleLowerCase('vi')}`} rows={filtered} columns={columns} getRowKey={(row) => row.id}/>
    </div>
  </section>
}
