import { useState } from 'react'
import { useProducts } from '../../products/queries/useProducts'
import { useStock } from '../../warehouses/queries/useStock'
import { useReceipts } from '../../stock-documents/queries/useReceipts'
import { useIssues } from '../../stock-documents/queries/useIssues'
import { Icon } from '../../../shared/components/Icon/Icon'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibDateRangeModal, type DateRange } from '../../../shared/components/LibDateRangeModal/LibDateRangeModal'
import { LibText } from '../../../shared/components/LibText/LibText'
import { QueryState } from '../../../shared/components/QueryState/QueryState'
import { StockChart } from '../components/StockChart'
import { useSession } from '../../auth/queries/useSession'
import { useSalesOrders } from '../../sales/queries/useSalesOrders'
import { formatPrice } from '../../../shared/format/formatPrice'

function inRange(date: string, range: DateRange) {
  const day = date.slice(0, 10)
  return (!range.from || day >= range.from) && (!range.to || day <= range.to)
}
function rangeLabel(range: DateRange) {
  if (!range.from && !range.to) return 'Tất cả thời gian'
  const format = (date: string) => date.split('-').reverse().join('/')
  if (!range.from) return `Đến ${format(range.to)}`
  if (!range.to) return `Từ ${format(range.from)}`
  return `${format(range.from)} – ${format(range.to)}`
}

export function ReportsPage() {
  const products = useProducts(); const stock = useStock(); const receipts = useReceipts(); const issues = useIssues()
  const session = useSession()
  const sales = useSalesOrders(session.data?.id)
  const [range, setRange] = useState<DateRange>({ from: '', to: '' })
  const [choosingRange, setChoosingRange] = useState(false)
  const loading = products.isPending || stock.isPending || receipts.isPending || issues.isPending
  const error = products.error || stock.error || receipts.error || issues.error
  const totals = new Map<string, number>()
  for (const item of stock.data ?? []) totals.set(item.productId, (totals.get(item.productId) ?? 0) + Number(item.quantity))
  const active = (products.data ?? []).filter((item) => item.isActive)
  const lowStock = active.filter((item) => (totals.get(item.id) ?? 0) < Number(item.minStock))
  const receiptCount = (receipts.data ?? []).filter((item) => inRange(item.receiptDate, range)).length
  const issueCount = (issues.data ?? []).filter((item) => inRange(item.issueDate, range)).length
  const filteredOrders = (sales.data ?? []).filter((item) => inRange(item.createdAt, range) && item.status !== 'Cancelled')
  const salesTotal = filteredOrders.reduce((sum, order) => sum + order.lines.reduce((lineSum, line) => lineSum + (Number(line.unitPrice) + Number(line.optionTotal)) * Number(line.quantity), 0), 0)
  const choose = <LibButton onClick={() => setChoosingRange(true)} className="min-h-10 rounded-lg border border-[#e9eaf0] bg-white px-3 text-xs font-medium text-[#625ccb]">Chọn thời gian</LibButton>
  return <section className="mx-auto max-w-[1500px] px-4 pb-12 pt-8 sm:px-8 lg:px-10">
    <div className="flex items-start gap-4"><div className="grid size-11 shrink-0 place-items-center rounded-xl bg-[#efedfd] text-[#6d67d4]"><Icon name="chart" size={21}/></div><div><LibText as="h1" className="text-2xl font-bold tracking-tight text-[#242535]">Báo cáo</LibText><LibText as="p" className="mt-2 text-[13px] text-[#858797]">Theo dõi tình hình kho và hoạt động của quán.</LibText></div></div>
    {loading || error ? <QueryState loading={loading} error={error} onRetry={() => { void products.refetch(); void stock.refetch(); void receipts.refetch(); void issues.refetch() }}/> : <>
      <div className="mt-7 flex flex-wrap items-end justify-between gap-3"><div><LibText as="h2" className="text-sm font-semibold">Tình hình kho hiện tại</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">Tính theo tồn đã xác nhận</LibText></div><div className="flex flex-wrap items-center gap-2"><LibText className="text-xs text-[#858797]">Phiếu: {rangeLabel(range)}</LibText>{choose}</div></div>
      <div className="mt-4 grid grid-cols-3 gap-2 sm:gap-3">{[{ label: 'Nguyên liệu đang theo dõi', value: active.length }, { label: 'Dưới mức tối thiểu', value: lowStock.length }, { label: 'Lô còn hàng', value: stock.data?.filter((item) => Number(item.quantity) > 0).length ?? 0 }].map((card) => <div key={card.label} className="min-w-0 rounded-xl border border-[#eceef2] bg-white p-3 sm:p-5"><LibText as="p" className="text-xs leading-4 text-[#858797]">{card.label}</LibText><LibText as="p" className="mt-3 text-2xl font-bold text-[#242535]">{card.value}</LibText></div>)}</div>
      <StockChart active={active.length} low={lowStock.length} receipts={receiptCount} issues={issueCount}/>
      <div className="mt-4 grid gap-4 lg:grid-cols-2"><div className="rounded-xl border border-[#eceef2] bg-white p-5"><LibText as="h2" className="text-sm font-semibold">Nguyên liệu cần bổ sung</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">So với mức tồn tối thiểu</LibText>{lowStock.length ? <div className="mt-4 grid gap-3">{lowStock.map((item) => <div key={item.id} className="flex items-center justify-between gap-3 border-t border-[#f0f0f4] pt-3"><div className="min-w-0"><LibText as="strong" className="block break-words text-xs text-[#343544]">{item.name}</LibText><LibText as="p" className="mt-1 break-all text-xs text-[#999aa8]">{item.sku}</LibText></div><LibText className="shrink-0 text-xs text-[#a86d3b]">{totals.get(item.id) ?? 0} / {item.minStock} {item.unit}</LibText></div>)}</div> : <LibText as="p" className="py-10 text-center text-xs text-[#858797]">Không có nguyên liệu dưới mức tối thiểu.</LibText>}</div><div className="rounded-xl border border-[#eceef2] bg-white p-5"><LibText as="h2" className="text-sm font-semibold">Phiếu kho</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">{rangeLabel(range)} · Tất cả trạng thái</LibText><div className="mt-5 grid grid-cols-2 gap-3"><div className="rounded-lg bg-[#f8f8fd] p-4"><LibText as="p" className="text-xs text-[#858797]">Phiếu nhập</LibText><LibText as="p" className="mt-2 text-xl font-bold">{receiptCount}</LibText></div><div className="rounded-lg bg-[#f8f8fd] p-4"><LibText as="p" className="text-xs text-[#858797]">Phiếu xuất</LibText><LibText as="p" className="mt-2 text-xl font-bold">{issueCount}</LibText></div></div></div></div>
    </>}
    <div className="mt-6 rounded-xl border border-[#eceef2] bg-white p-5"><div className="flex flex-wrap items-center justify-between gap-3"><div><LibText as="h2" className="text-sm font-semibold">Đơn bán</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">{rangeLabel(range)}</LibText></div>{choose}</div>{!session.data ? <LibText as="p" className="py-8 text-center text-xs text-[#858797]">Đăng nhập để xem số liệu đơn bán.</LibText> : sales.isPending ? <LibText as="p" className="py-8 text-center text-xs text-[#858797]">Đang tải...</LibText> : sales.error ? <LibText as="p" role="alert" className="py-8 text-center text-xs text-red-600">Không thể tải đơn bán. Kiểm tra quyền truy cập.</LibText> : <><div className="mt-5 grid grid-cols-2 gap-3"><div className="rounded-lg bg-[#f8f8fd] p-4"><LibText as="p" className="text-xs text-[#858797]">Số đơn</LibText><LibText as="p" className="mt-2 text-xl font-bold">{filteredOrders.length}</LibText></div><div className="rounded-lg bg-[#f8f8fd] p-4"><LibText as="p" className="text-xs text-[#858797]">Giá trị đơn</LibText><LibText as="p" className="mt-2 text-xl font-bold">{formatPrice(salesTotal)}</LibText></div></div><LibText as="p" className="mt-3 text-xs leading-5 text-[#858797]">Tổng giá trị đơn đã lưu, chưa phản ánh thanh toán hoặc doanh thu thực thu.</LibText></>}</div>
    {choosingRange && <LibDateRangeModal value={range} onApply={setRange} onClose={() => setChoosingRange(false)}/>}
  </section>
}
