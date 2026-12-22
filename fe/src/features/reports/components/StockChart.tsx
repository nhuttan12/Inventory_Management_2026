import { LibText } from '../../../shared/components/LibText/LibText'

export function StockChart({ active, low, receipts, issues }: { active: number; low: number; receipts: number; issues: number }) {
  const rows = [
    { label: 'Đủ mức tối thiểu', value: Math.max(0, active - low), color: 'bg-[#706ad7]' },
    { label: 'Dưới mức tối thiểu', value: low, color: 'bg-[#e6a354]' },
    { label: 'Phiếu nhập', value: receipts, color: 'bg-[#69bba1]' },
    { label: 'Phiếu xuất', value: issues, color: 'bg-[#7fb4dd]' },
  ]
  const maximum = Math.max(1, ...rows.map((row) => row.value))
  return <section className="mt-4 rounded-xl border border-[#eceef2] bg-white p-4 sm:p-5" aria-labelledby="stock-chart-title">
    <LibText as="h2" id="stock-chart-title" className="text-sm font-semibold text-[#343544]">Tổng quan kho và phiếu</LibText>
    <LibText as="p" className="mt-1 text-xs leading-5 text-[#858797]">Số nguyên liệu đang theo dõi và số phiếu ở tất cả trạng thái</LibText>
    <ul className="mt-5 grid gap-4">{rows.map((row) => <li key={row.label} className="grid grid-cols-[minmax(0,1fr)_auto] items-center gap-x-3 gap-y-2 sm:grid-cols-[160px_minmax(0,1fr)_32px]"><LibText className="text-xs text-[#666877]">{row.label}</LibText><LibText className="text-right text-xs font-semibold tabular-nums text-[#343544] sm:col-start-3">{row.value}</LibText><div aria-hidden="true" className="col-span-2 h-2.5 overflow-hidden rounded-full bg-[#f0f0f5] sm:col-span-1 sm:col-start-2 sm:row-start-1"><div className={`h-full rounded-full ${row.color}`} style={{ width: `${row.value / maximum * 100}%` }}/></div></li>)}</ul>
  </section>
}
