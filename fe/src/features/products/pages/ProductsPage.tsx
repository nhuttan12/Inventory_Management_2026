import { InventoryList, type InventoryRow } from '../../../shared/components/InventoryList/InventoryList'
import { LibLabel } from '../../../shared/components/LibLabel/LibLabel'

const products: InventoryRow[] = [
  { id: 'SP001', title: 'Bàn phím không dây', subtitle: 'SP001', searchText: 'SP001 Bàn phím không dây Phụ kiện', cells: [{ label: 'Danh mục', value: 'Phụ kiện' }, { label: 'Đơn vị', value: 'Cái' }, { label: 'Trạng thái', value: <LibLabel type="completed">Đang kinh doanh</LibLabel> }] },
  { id: 'SP002', title: 'Chuột không dây', subtitle: 'SP002', searchText: 'SP002 Chuột không dây Phụ kiện', cells: [{ label: 'Danh mục', value: 'Phụ kiện' }, { label: 'Đơn vị', value: 'Cái' }, { label: 'Trạng thái', value: <LibLabel type="completed">Đang kinh doanh</LibLabel> }] },
  { id: 'SP003', title: 'Thùng carton', subtitle: 'SP003', searchText: 'SP003 Thùng carton Vật tư', cells: [{ label: 'Danh mục', value: 'Vật tư' }, { label: 'Đơn vị', value: 'Thùng' }, { label: 'Trạng thái', value: <LibLabel type="completed">Đang kinh doanh</LibLabel> }] },
]
export function ProductsPage() { return <InventoryList title="Sản phẩm" description="Theo dõi và tìm kiếm danh mục sản phẩm của bạn." icon="box" searchPlaceholder="Tìm sản phẩm theo tên hoặc SKU..." rows={products}/> }
