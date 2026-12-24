import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import type { components } from '../../../shared/api/generated/schema'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibChoice } from '../../../shared/components/LibChoice/LibChoice'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'

type Product = components['schemas']['ProductDto']
export function EditProductModal({ product, onClose }: { product: Product; onClose: () => void }) {
  const [name, setName] = useState(product.name); const [sku, setSku] = useState(product.sku); const [unit, setUnit] = useState(product.unit); const [active, setActive] = useState(product.isActive)
  const client = useQueryClient(); const toast = useToast()
  const save = useMutation({ mutationFn: async () => {
    const { error, response } = await api.PUT('/api/inventory/products/{id}/details', { params: { path: { id: product.id } }, body: { name: name.trim(), sku: sku.trim(), unit: unit.trim(), isActive: active } })
    if (!response.ok) throw response.status === 409 ? new Error('Mã SKU đã tồn tại.') : apiError(error)
  }, onSuccess: async () => { await client.invalidateQueries({ queryKey: ['inventory'] }); toast('Đã cập nhật nguyên liệu.', 'success'); onClose() } })
  const submit = (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); if (name.trim() && sku.trim() && unit.trim()) save.mutate() }
  return <Modal open title="Sửa nguyên liệu" onClose={onClose}><form onSubmit={submit} className="mt-5 grid gap-4">
    <label className="grid gap-2 text-sm">Mã SKU<LibInput required maxLength={100} value={sku} onChange={(e) => setSku(e.target.value)}/></label>
    <label className="grid gap-2 text-sm">Tên nguyên liệu<LibInput required maxLength={200} value={name} onChange={(e) => setName(e.target.value)}/></label>
    <label className="grid gap-2 text-sm">Đơn vị<LibInput required maxLength={50} value={unit} onChange={(e) => setUnit(e.target.value)}/></label>
    <LibText as="p" className="text-xs leading-5 text-[#858797]">Đổi đơn vị không tự động quy đổi số lượng tồn hoặc định lượng công thức.</LibText>
    <label className="flex items-center gap-2 text-sm"><LibChoice type="checkbox" checked={active} onChange={(e) => setActive(e.target.checked)}/>Đang sử dụng</label>
    {save.error && <LibText as="p" role="alert" className="text-sm text-red-600">{save.error.message}</LibText>}
    <LibButton type="submit" disabled={save.isPending} className="min-h-11 rounded-lg bg-[#7068d8] px-4 text-sm font-semibold text-white disabled:opacity-50">{save.isPending ? 'Đang lưu...' : 'Lưu thay đổi'}</LibButton>
  </form></Modal>
}
