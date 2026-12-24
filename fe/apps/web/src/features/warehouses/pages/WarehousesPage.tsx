import { useState } from 'react'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { StockAdjustmentModal } from '../components/StockAdjustmentModal'
import { InventoryList, type InventoryRow } from '../../../shared/components/InventoryList/InventoryList'
import { LibLabel } from '../../../shared/components/LibLabel/LibLabel'
import { QueryState } from '../../../shared/components/QueryState/QueryState'
import { useStock } from '../queries/useStock'
import { useStockHistory } from '../queries/useStockHistory'
import { useSession } from '../../auth/queries/useSession'
import { LibText } from '../../../shared/components/LibText/LibText'

export function WarehousesPage() {
  const [adjusting, setAdjusting] = useState(false)
  const stock = useStock()
  const session = useSession()
  const history = useStockHistory(session.data?.id)
  const rows: InventoryRow[] = (stock.data ?? []).map((item) => ({ id: item.lotProductId, title: item.productName, subtitle: item.sku, searchText: `${item.sku} ${item.productName} ${item.lotCode}`, cells: [{ label: 'Tồn hiện tại', value: `${item.quantity} ${item.unit}` }, { label: 'Lô', value: item.lotCode }, { label: 'Trạng thái', value: <LibLabel type={Number(item.quantity) > 0 ? 'completed' : 'neutral'}>{Number(item.quantity) > 0 ? 'Còn hàng' : 'Hết hàng'}</LibLabel> }] }))
  if (stock.isPending || stock.error) return <QueryState loading={stock.isPending} error={stock.error} onRetry={() => void stock.refetch()}/>
  return <><InventoryList title="Kho hàng" description="Theo dõi tồn kho theo sản phẩm và lô đã xác nhận." icon="warehouse" searchPlaceholder="Tìm sản phẩm hoặc mã lô..." rows={rows} action={<LibButton disabled={!session.data || !stock.data?.length} onClick={() => setAdjusting(true)} className="min-h-10 rounded-lg bg-[#6d67d4] px-4 text-xs font-semibold text-white disabled:opacity-50">Kiểm kê / điều chỉnh</LibButton>}/>{adjusting && <StockAdjustmentModal lots={stock.data ?? []} onClose={() => setAdjusting(false)}/>}<section className="mx-auto max-w-[1500px] px-4 pb-12 sm:px-8 lg:px-10"><div className="rounded-xl border border-[#eceef2] bg-white p-4 sm:p-5"><LibText as="h2" className="text-sm font-semibold">Lịch sử biến động kho</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">Tối đa 1.000 biến động gần nhất</LibText>{!session.data ? <LibText as="p" className="py-8 text-center text-xs text-[#858797]">Đăng nhập để xem lịch sử.</LibText> : history.isPending ? <LibText as="p" className="py-8 text-center text-xs text-[#858797]">Đang tải...</LibText> : history.error ? <LibText as="p" role="alert" className="py-8 text-center text-xs text-red-600">Không thể tải lịch sử. Kiểm tra quyền truy cập.</LibText> : !history.data.length ? <LibText as="p" className="py-8 text-center text-xs text-[#858797]">Chưa có biến động.</LibText> : <div className="mt-4 grid gap-2">{history.data.map((item) => <div key={item.id} className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-[#eeeef4] p-3"><div><LibText as="strong" className="block text-xs text-[#343544]">{item.productName} · {item.sku}</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">Lô {item.lotCode} · {item.adjustmentReason ? `Điều chỉnh: ${item.adjustmentReason}` : item.issueNo ?? item.receiptNo} · {new Date(item.createdAt).toLocaleString('vi-VN')}</LibText></div><LibText className={`text-sm font-semibold ${Number(item.quantityDelta) > 0 ? 'text-emerald-600' : 'text-orange-600'}`}>{Number(item.quantityDelta) > 0 ? '+' : ''}{item.quantityDelta} {item.unit}</LibText></div>)}</div>}</div></section></>
}
