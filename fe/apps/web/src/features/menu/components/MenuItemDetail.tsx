import { LibSelect } from '../../../shared/components/LibSelect/LibSelect'
import { useState, type FormEvent } from 'react'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibLabel } from '../../../shared/components/LibLabel/LibLabel'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import { useAssignMenuSize, useChangeMenu, type MenuItem, type MenuMetadata } from '../queries/useMenu'
import { formatPrice } from '../../../shared/format/formatPrice'
import { RecipeEditor } from './RecipeEditor'
import { MenuEditPanel } from './MenuEditPanel'
import { ClassificationEditor } from './ClassificationEditor'
import type { EditMenu } from '../queries/useEditMenu'

export type KnownSize = { id: string; name: string; code: string }

export function MenuItemDetail({ item, sizes, groups, categories, onClose }: { item: MenuItem; sizes: KnownSize[]; groups: MenuMetadata['optionGroups']; categories: MenuMetadata['categories']; onClose: () => void }) {
  const assign = useAssignMenuSize()
  const assignGroup = useChangeMenu()
  const toast = useToast()
  const remaining = sizes.filter((size) => !item.sizes.some((current) => current.sizeId === size.id) && size.code !== 'BASE')
  const [adding, setAdding] = useState(false)
  const [editing, setEditing] = useState(false)
  const [editingPrice, setEditingPrice] = useState<EditMenu | null>(null)
  const [sizeId, setSizeId] = useState('')
  const [price, setPrice] = useState('')
  const [recipeSizeId, setRecipeSizeId] = useState('')
  const [groupId, setGroupId] = useState('')
  const remainingGroups = groups.filter((group) => group.isActive && !item.optionGroups.some((current) => current.id === group.id))
  const submitGroup = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!remainingGroups.some((group) => group.id === groupId)) return
    try { await assignGroup.mutateAsync({ type: 'assignGroup', id: item.id, groupId }); setGroupId(''); toast('Đã gắn nhóm tùy chọn cho món.', 'success') } catch { /* Hiển thị lỗi từ API. */ }
  }
  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const parsed = Number(price)
    if (!remaining.some((size) => size.id === sizeId) || !price.trim() || !Number.isFinite(parsed) || parsed < 0) return
    try { await assign.mutateAsync({ id: item.id, sizeId, price: parsed }); setAdding(false); setPrice(''); setSizeId(''); toast('Đã thêm size cho món.', 'success') } catch { /* Hiển thị lỗi trong biểu mẫu. */ }
  }
  return <Modal open title="Chi tiết món" onClose={onClose}>
    <div className="mt-5 flex items-start justify-between gap-3"><div><LibText as="p" className="text-xs text-[#858797]">{item.categoryName} · {item.code}</LibText><LibText as="h3" className="mt-1 text-lg font-semibold text-[#242535]">{item.name}</LibText></div><div className="flex items-center gap-2"><LibLabel type={item.isActive ? 'completed' : 'neutral'}>{item.isActive ? 'Đang bán' : 'Ngừng bán'}</LibLabel><LibButton onClick={() => setEditing((value) => !value)} className="rounded-lg bg-[#efedfd] px-2 py-1 text-xs text-[#625ccb]">{editing ? 'Đóng sửa' : 'Chỉnh sửa'}</LibButton></div></div>
    {editing && <MenuEditPanel item={item} categories={categories} onDone={() => setEditing(false)}/>}
    {item.description && <LibText as="p" className="mt-3 text-sm text-[#858797]">{item.description}</LibText>}
    <div className="mt-6 flex items-center justify-between gap-2"><LibText as="h4" className="text-sm font-semibold">Size và giá</LibText>{remaining.length > 0 && !adding && <LibButton onClick={() => setAdding(true)} className="text-xs font-semibold text-[#6d67d4]">+ Thêm size</LibButton>}</div>
    <div className="mt-3 grid gap-2">{item.sizes.length ? item.sizes.map((size) => <div key={size.id} className="flex items-center justify-between gap-3 rounded-lg border border-[#eeeef4] px-3 py-2.5 text-sm"><LibText className="text-[#666877]">{size.code === 'BASE' ? 'Giá niêm yết · chưa rõ size' : `${size.name} (${size.code})`}</LibText><div className="flex items-center gap-2"><LibText className="shrink-0 font-semibold text-[#343544]">{formatPrice(size.price)}</LibText><LibButton aria-label={`Sửa giá ${size.name}`} onClick={() => setEditingPrice({ type: 'price', id: size.id, itemId: item.id, price: Number(size.price) })} className="px-2 py-1 text-xs text-[#625ccb]">Sửa giá</LibButton></div></div>) : <LibText as="p" className="text-xs text-[#858797]">Chưa có size và giá cho món này.</LibText>}</div>
    {editingPrice && <ClassificationEditor key={editingPrice.id} initial={editingPrice} onClose={() => setEditingPrice(null)}/>}
    {item.sizes.length > 0 && <div className="mt-3"><label className="grid gap-1 text-xs text-[#555765]">Công thức theo size<LibSelect value={recipeSizeId} onChange={(event) => setRecipeSizeId(event.target.value)}><option value="">Chọn size</option>{item.sizes.filter((size) => size.isActive).map((size) => <option key={size.id} value={size.id}>{size.name}</option>)}</LibSelect></label>{recipeSizeId && <RecipeEditor key={recipeSizeId} sizeId={recipeSizeId}/>}</div>}
    {adding && <form onSubmit={(event) => void submit(event)} className="mt-3 grid gap-3 rounded-lg bg-[#f8f8fd] p-3"><label className="grid gap-1 text-xs text-[#555765]">Size<LibSelect required value={sizeId} onChange={(event) => setSizeId(event.target.value)} className="min-h-10 rounded-lg border border-[#e9eaf0] bg-white px-3"><option value="">Chọn size</option>{remaining.map((size) => <option key={size.id} value={size.id}>{size.name} ({size.code})</option>)}</LibSelect></label><label className="grid gap-1 text-xs text-[#555765]">Giá bán (đồng)<LibInput required inputMode="numeric" value={price} onChange={(event) => setPrice(event.target.value)}/></label>{assign.error && <LibText as="p" role="alert" className="text-xs text-red-600">{assign.error.message}</LibText>}<div className="flex justify-end gap-2"><LibButton onClick={() => setAdding(false)} className="px-3 py-2 text-xs text-[#77798b]">Hủy</LibButton><LibButton type="submit" disabled={assign.isPending} className="rounded-lg bg-[#6d67d4] px-3 py-2 text-xs font-semibold text-white disabled:opacity-50">{assign.isPending ? 'Đang lưu...' : 'Lưu size'}</LibButton></div></form>}
    <div className="mt-6"><LibText as="h4" className="text-sm font-semibold">Tùy chọn và topping</LibText>{item.optionGroups.length ? item.optionGroups.map((group) => <div key={group.id} className="mt-3 rounded-lg border border-[#eeeef4] p-3"><LibText as="p" className="text-sm font-medium">{group.name}</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">Chọn từ {group.minSelections} đến {group.maxSelections}</LibText><div className="mt-2 grid gap-2">{group.options.map((option) => <div key={option.id} className="flex justify-between gap-2 text-xs text-[#666877]"><LibText>{option.name}</LibText><LibText>{option.priceAdjustment ? `+${formatPrice(option.priceAdjustment)}` : 'Không phụ thu'}</LibText></div>)}</div></div>) : <LibText as="p" className="mt-2 text-xs text-[#858797]">Món này chưa có nhóm tùy chọn.</LibText>}</div>
    {remainingGroups.length > 0 && <form onSubmit={(event) => void submitGroup(event)} className="mt-3 grid gap-2 rounded-lg bg-[#f8f8fd] p-3"><label className="grid gap-1 text-xs text-[#555765]">Gắn nhóm tùy chọn<LibSelect required value={groupId} onChange={(event) => setGroupId(event.target.value)} className="min-h-10 rounded-lg border border-[#e9eaf0] bg-white px-3"><option value="">Chọn nhóm</option>{remainingGroups.map((group) => <option key={group.id} value={group.id}>{group.name}</option>)}</LibSelect></label>{assignGroup.error && <LibText as="p" role="alert" className="text-xs text-red-600">{assignGroup.error.message}</LibText>}<LibButton type="submit" disabled={assignGroup.isPending} className="min-h-10 rounded-lg bg-[#6d67d4] text-xs font-semibold text-white disabled:opacity-50">Gắn nhóm</LibButton></form>}
  </Modal>
}
