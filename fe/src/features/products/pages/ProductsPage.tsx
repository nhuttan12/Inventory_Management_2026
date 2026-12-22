import { InventoryList, type InventoryRow } from '../../../shared/components/InventoryList/InventoryList'
import { LibLabel } from '../../../shared/components/LibLabel/LibLabel'
import { QueryState } from '../../../shared/components/QueryState/QueryState'
import { useProducts } from '../queries/useProducts'
import { useCreateProduct } from '../queries/useCreateProduct'
import { useState, type FormEvent } from 'react'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'

export function ProductsPage() {
  const products = useProducts()
  const createProduct = useCreateProduct()
  const showToast = useToast()
  const [open, setOpen] = useState(false)
  const [sku, setSku] = useState('')
  const [name, setName] = useState('')
  const [unit, setUnit] = useState('')
  const [minStock, setMinStock] = useState('0')
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const minimum = Number(minStock)
    if (!sku.trim() || !name.trim() || !unit.trim() || !minStock.trim() || !Number.isFinite(minimum) || minimum < 0) return
    try {
      await createProduct.mutateAsync({ sku, name, unit, minStock: minimum, isActive: true })
      setOpen(false); setSku(''); setName(''); setUnit(''); setMinStock('0')
      showToast('Đã thêm nguyên liệu.', 'success')
    } catch { /* Hiển thị lỗi trong biểu mẫu. */ }
  }
  const rows: InventoryRow[] = (products.data ?? []).map((item) => ({ id: item.id, title: item.name, subtitle: item.sku, searchText: `${item.sku} ${item.name}`, cells: [{ label: 'Đơn vị', value: item.unit }, { label: 'Tồn tối thiểu', value: String(item.minStock) }, { label: 'Trạng thái', value: <LibLabel type={item.isActive ? 'completed' : 'neutral'}>{item.isActive ? 'Đang kinh doanh' : 'Ngừng kinh doanh'}</LibLabel> }] }))
  if (products.isPending || products.error) return <QueryState loading={products.isPending} error={products.error} onRetry={() => void products.refetch()}/>
  return <>
    <InventoryList title="Nguyên liệu" description="Theo dõi nguyên liệu và vật tư trong quán." icon="box" searchPlaceholder="Tìm nguyên liệu theo tên hoặc SKU..." rows={rows} action={<LibButton onClick={() => { createProduct.reset(); setOpen(true) }} className="rounded-lg bg-[#7068d8] px-4 py-2.5 text-sm font-semibold text-white hover:bg-[#6058c3]">Thêm nguyên liệu</LibButton>}/>
    <Modal open={open} title="Thêm nguyên liệu" onClose={() => setOpen(false)}>
      <form onSubmit={(event) => void submit(event)} className="mt-5 space-y-4">
        <label className="block text-sm text-[#343544]">Mã SKU<LibInput required maxLength={100} value={sku} onChange={(event) => setSku(event.target.value)} className="mt-2" /></label>
        <label className="block text-sm text-[#343544]">Tên nguyên liệu<LibInput required maxLength={200} value={name} onChange={(event) => setName(event.target.value)} className="mt-2" /></label>
        <label className="block text-sm text-[#343544]">Đơn vị<LibInput required maxLength={50} value={unit} onChange={(event) => setUnit(event.target.value)} className="mt-2" /></label>
        <label className="block text-sm text-[#343544]">Tồn tối thiểu<LibInput required inputMode="decimal" value={minStock} onChange={(event) => setMinStock(event.target.value)} className="mt-2" /></label>
        {createProduct.error && <LibText as="p" role="alert" className="text-sm text-red-600">{createProduct.error.message}</LibText>}
        <LibButton type="submit" disabled={createProduct.isPending} className="w-full rounded-lg bg-[#7068d8] px-4 py-3 text-sm font-semibold text-white disabled:opacity-50">{createProduct.isPending ? 'Đang lưu...' : 'Lưu nguyên liệu'}</LibButton>
      </form>
    </Modal>
  </>
}
