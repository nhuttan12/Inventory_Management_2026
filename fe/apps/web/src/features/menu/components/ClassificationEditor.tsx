import { useState, type FormEvent } from 'react'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibText } from '../../../shared/components/LibText/LibText'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import { useEditMenu, type EditMenu } from '../queries/useEditMenu'

export function ClassificationEditor({ initial, onClose }: { initial: EditMenu; onClose: () => void }) {
  const [value, setValue] = useState<EditMenu>(initial)
  const save = useEditMenu(); const toast = useToast()
  const submit = async (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault()
    if ('name' in value && !value.name.trim()) return
    if (value.type === 'group' && (!Number.isInteger(value.minSelections) || !Number.isInteger(value.maxSelections) || value.minSelections < 0 || value.maxSelections < 1 || value.minSelections > value.maxSelections)) return
    try { await save.mutateAsync(value); toast('Đã cập nhật.', 'success'); onClose() } catch { /* Hiển thị lỗi trong biểu mẫu. */ }
  }
  const label = 'grid gap-1 text-xs font-medium text-[#555765]'
  return <form onSubmit={(e) => void submit(e)} className="mt-3 grid gap-3 rounded-lg border border-[#e8e6fa] bg-[#faf9ff] p-3">
    <LibText as="h4" className="text-sm font-semibold">{value.type === 'price' ? 'Sửa giá bán' : 'Sửa phân loại'}</LibText>
    {'name' in value && <label className={label}>Tên<LibInput required maxLength={value.type === 'category' ? 200 : 100} value={value.name} onChange={(e) => setValue({ ...value, name: e.target.value })}/></label>}
    {value.type === 'size' && <label className={label}>Mã size<LibInput required maxLength={50} value={value.code} onChange={(e) => setValue({ ...value, code: e.target.value })}/></label>}
    {value.type === 'group' && <div className="grid grid-cols-2 gap-2"><label className={label}>Chọn ít nhất<LibInput type="number" min="0" step="1" required value={value.minSelections} onChange={(e) => setValue({ ...value, minSelections: Number(e.target.value) })}/></label><label className={label}>Chọn nhiều nhất<LibInput type="number" min="1" step="1" required value={value.maxSelections} onChange={(e) => setValue({ ...value, maxSelections: Number(e.target.value) })}/></label></div>}
    {value.type === 'option' && <label className={label}>Phụ thu (đồng)<LibInput type="number" min="0" step="0.01" required value={value.priceAdjustment} onChange={(e) => setValue({ ...value, priceAdjustment: Number(e.target.value) })}/></label>}
    {value.type === 'price' && <label className={label}>Giá bán (đồng)<LibInput type="number" min="0" step="0.01" required value={value.price} onChange={(e) => setValue({ ...value, price: Number(e.target.value) })}/></label>}
    {value.type === 'group' && value.minSelections > value.maxSelections && <LibText role="alert" className="text-xs text-red-600">Số tối thiểu không được lớn hơn số tối đa.</LibText>}
    {save.error && <LibText role="alert" className="text-xs text-red-600">{save.error.message}</LibText>}
    <div className="flex justify-end gap-2"><LibButton onClick={onClose} className="px-3 py-2 text-xs">Hủy</LibButton><LibButton type="submit" disabled={save.isPending} className="rounded-lg bg-[#6d67d4] px-3 py-2 text-xs font-semibold text-white">{save.isPending ? 'Đang lưu...' : 'Lưu thay đổi'}</LibButton></div>
  </form>
}
