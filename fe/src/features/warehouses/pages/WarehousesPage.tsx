import { InventoryList, type InventoryRow } from '../../../shared/components/InventoryList/InventoryList'
import { LibLabel } from '../../../shared/components/LibLabel/LibLabel'

const stock: InventoryRow[] = [
  { id: 'SP001', title: 'Bàn phím không dây', subtitle: 'SP001', searchText: 'SP001 Bàn phím không dây LO-A01', cells: [{ label: 'Tồn hiện tại', value: '20 cái' }, { label: 'Lô đã nhập', value: 'LO-A01' }, { label: 'Trạng thái', value: <LibLabel type="completed">Còn hàng</LibLabel> }] },
  { id: 'SP002', title: 'Chuột không dây', subtitle: 'SP002', searchText: 'SP002 Chuột không dây LO-A01', cells: [{ label: 'Tồn hiện tại', value: '30 cái' }, { label: 'Lô đã nhập', value: 'LO-A01' }, { label: 'Trạng thái', value: <LibLabel type="completed">Còn hàng</LibLabel> }] },
  { id: 'SP003', title: 'Thùng carton', subtitle: 'SP003', searchText: 'SP003 Thùng carton LO-A02', cells: [{ label: 'Tồn hiện tại', value: '50 thùng' }, { label: 'Lô đã nhập', value: 'LO-A02' }, { label: 'Trạng thái', value: <LibLabel type="completed">Còn hàng</LibLabel> }] },
]
export function WarehousesPage() { return <InventoryList title="Kho hàng" description="Theo dõi tồn kho của kho duy nhất theo sản phẩm và lô đã xác nhận." icon="warehouse" searchPlaceholder="Tìm sản phẩm hoặc mã lô..." rows={stock}/> }
