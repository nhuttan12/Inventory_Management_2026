import { useState, type FormEvent } from 'react'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import { formatPrice } from '../../../shared/format/formatPrice'
import { useChangeMenu, type MenuMetadata } from '../queries/useMenu'
import { RecipeEditor } from './RecipeEditor'
import { ClassificationEditor } from './ClassificationEditor'
import type { EditMenu } from '../queries/useEditMenu'

type Tab = 'category' | 'size' | 'group'
export function MenuSettingsModal({ data, onClose }: { data: MenuMetadata; onClose: () => void }) {
  const [tab, setTab] = useState<Tab>('category')
  const [name, setName] = useState('')
  const [code, setCode] = useState('')
  const [min, setMin] = useState('0')
  const [max, setMax] = useState('1')
  const [groupId, setGroupId] = useState('')
  const [option, setOption] = useState('')
  const [price, setPrice] = useState('0')
  const [recipeOptionId, setRecipeOptionId] = useState('')
  const [editing, setEditing] = useState<EditMenu | null>(null)
  const change = useChangeMenu()
  const toast = useToast()
  const groups = data.optionGroups.filter((group) => group.isActive)
  const selected = groups.find((group) => group.id === groupId)
  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!name.trim()) return
    try {
      if (tab === 'category') await change.mutateAsync({ type: 'category', name: name.trim() })
      if (tab === 'size') { if (!code.trim()) return; await change.mutateAsync({ type: 'size', name: name.trim(), code: code.trim(), sortOrder: data.sizes.length }) }
      if (tab === 'group') { const minimum = Number(min), maximum = Number(max); if (!Number.isInteger(minimum) || !Number.isInteger(maximum) || minimum < 0 || maximum < 1 || minimum > maximum) return; await change.mutateAsync({ type: 'group', name: name.trim(), minSelections: minimum, maxSelections: maximum }) }
      setName(''); setCode(''); toast('Đã thêm phân loại thực đơn.', 'success')
    } catch { /* Hiển thị lỗi từ API. */ }
  }
  const submitOption = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const parsed = Number(price)
    if (!selected || !option.trim() || !price.trim() || !Number.isFinite(parsed) || parsed < 0) return
    try { await change.mutateAsync({ type: 'option', groupId: selected.id, name: option.trim(), priceAdjustment: parsed }); setOption(''); setPrice('0'); toast('Đã thêm lựa chọn.', 'success') } catch { /* Hiển thị lỗi từ API. */ }
  }
  const inputClass = 'grid gap-1 text-xs font-medium text-[#555765]'
  return <Modal open title="Phân loại thực đơn" onClose={onClose}>
    <div className="mt-5 max-h-[65vh] overflow-y-auto pr-1">
      <div className="grid grid-cols-3 gap-1 rounded-xl bg-[#f5f5fa] p-1" aria-label="Loại phân loại">{([{ key: 'category', label: 'Nhóm món' }, { key: 'size', label: 'Size' }, { key: 'group', label: 'Tùy chọn & topping' }] as const).map((value) => <LibButton key={value.key} aria-pressed={tab === value.key} onClick={() => { setTab(value.key); setName(''); setEditing(null); change.reset() }} className={`min-h-11 rounded-lg px-2 py-2 text-xs font-semibold leading-4 transition-colors ${tab === value.key ? 'bg-white text-[#625ccb] shadow-sm' : 'text-[#858797] hover:text-[#454354]'}`}>{value.label}</LibButton>)}</div>
      <div className="mt-5 flex items-baseline justify-between gap-2"><LibText as="h3" className="text-sm font-semibold text-[#343544]">{tab === 'category' ? 'Danh sách nhóm món' : tab === 'size' ? 'Danh sách size' : 'Nhóm tùy chọn'}</LibText><LibText className="text-xs text-[#999aa8]">{tab === 'category' ? data.categories.length : tab === 'size' ? data.sizes.length : groups.length} mục</LibText></div>
      <div className="mt-3 overflow-hidden rounded-xl border border-[#ececf3]">
        {tab === 'category' && data.categories.map((v) => <div key={v.id} className={`flex items-center justify-between gap-3 border-b border-[#f0f0f4] px-4 py-3 last:border-b-0 ${editing?.type === 'category' && editing.id === v.id ? 'bg-[#f5f4ff]' : 'bg-white'}`}><LibText className="min-w-0 break-words text-sm font-medium text-[#343544]">{v.name}</LibText><LibButton aria-label={`Sửa nhóm món ${v.name}`} onClick={() => setEditing({ type: 'category', id: v.id, name: v.name })} className="shrink-0 rounded-lg px-3 py-2 text-xs font-semibold text-[#625ccb] hover:bg-[#efedfd]">Sửa</LibButton></div>)}
        {tab === 'size' && data.sizes.map((v) => <div key={v.id} className={`flex items-center justify-between gap-3 border-b border-[#f0f0f4] px-4 py-3 last:border-b-0 ${editing?.type === 'size' && editing.id === v.id ? 'bg-[#f5f4ff]' : 'bg-white'}`}><div className="min-w-0"><LibText as="p" className="break-words text-sm font-medium text-[#343544]">{v.name}</LibText><LibText as="p" className="mt-1 text-xs text-[#999aa8]">Mã: {v.code}</LibText></div><LibButton aria-label={`Sửa size ${v.name}`} onClick={() => setEditing({ type: 'size', id: v.id, name: v.name, code: v.code, sortOrder: Number(v.sortOrder) })} className="shrink-0 rounded-lg px-3 py-2 text-xs font-semibold text-[#625ccb] hover:bg-[#efedfd]">Sửa</LibButton></div>)}
        {tab === 'group' && groups.map((v) => <LibButton key={v.id} onClick={() => { setGroupId(v.id); setEditing(null); setRecipeOptionId('') }} aria-pressed={groupId === v.id} className={`flex min-h-14 w-full items-center justify-between gap-3 border-b border-[#f0f0f4] px-4 py-3 text-left last:border-b-0 ${groupId === v.id ? 'bg-[#f5f4ff]' : 'bg-white hover:bg-[#fafafd]'}`}><div className="min-w-0"><LibText as="p" className={`break-words text-sm font-medium ${groupId === v.id ? 'text-[#625ccb]' : 'text-[#343544]'}`}>{v.name}</LibText><LibText as="p" className="mt-1 text-xs text-[#999aa8]">{v.options.length} lựa chọn · Chọn {v.minSelections}–{v.maxSelections}</LibText></div><LibText className={`shrink-0 text-xs font-semibold ${groupId === v.id ? 'text-[#625ccb]' : 'text-[#999aa8]'}`}>{groupId === v.id ? 'Đang chọn' : 'Xem'}</LibText></LibButton>)}
        {(tab === 'category' ? data.categories.length : tab === 'size' ? data.sizes.length : groups.length) === 0 && <LibText as="p" className="px-4 py-6 text-center text-xs text-[#999aa8]">Chưa có phân loại nào.</LibText>}
      </div>
      {editing && <ClassificationEditor key={`${editing.type}-${editing.id}`} initial={editing} onClose={() => setEditing(null)}/>}
      <form onSubmit={(event) => void submit(event)} className="mt-5 grid gap-3 rounded-xl border border-[#ececf3] p-4"><LibText as="h3" className="text-sm font-semibold">{tab === 'category' ? 'Thêm nhóm món' : tab === 'size' ? 'Thêm size' : 'Thêm nhóm tùy chọn'}</LibText><label className={inputClass}>Tên<LibInput required maxLength={tab === 'category' ? 200 : 100} value={name} onChange={(event) => setName(event.target.value)} /></label>{tab === 'size' && <label className={inputClass}>Mã size<LibInput required maxLength={50} value={code} onChange={(event) => setCode(event.target.value)} placeholder="Ví dụ: M" /></label>}{tab === 'group' && <div className="grid grid-cols-2 gap-3"><label className={inputClass}>Chọn ít nhất<LibInput type="number" min="0" required value={min} onChange={(event) => setMin(event.target.value)}/></label><label className={inputClass}>Chọn nhiều nhất<LibInput type="number" min="1" required value={max} onChange={(event) => setMax(event.target.value)}/></label></div>}<LibButton type="submit" disabled={change.isPending} className="min-h-10 rounded-lg bg-[#6d67d4] px-4 text-xs font-semibold text-white disabled:opacity-50">{change.isPending ? 'Đang lưu...' : 'Thêm'}</LibButton></form>
      {tab === 'group' && selected && <div className="mt-4 rounded-xl bg-[#f8f8fd] p-4"><div className="flex items-center justify-between gap-2"><LibText as="h3" className="text-sm font-semibold">{selected.name} · chọn {selected.minSelections}–{selected.maxSelections}</LibText><LibButton onClick={() => setEditing({ type: 'group', id: selected.id, name: selected.name, minSelections: Number(selected.minSelections), maxSelections: Number(selected.maxSelections) })} className="px-2 py-1 text-xs text-[#625ccb]">Sửa nhóm</LibButton></div><div className="mt-2 grid gap-2">{selected.options.map((value) => <div key={value.id} className="flex justify-between gap-2 text-xs text-[#666877]"><LibButton onClick={() => setRecipeOptionId(recipeOptionId === value.id ? '' : value.id)} className="text-left font-medium text-[#625ccb]">{value.name}</LibButton><div className="flex items-center gap-2"><LibText>+{formatPrice(value.priceAdjustment)}</LibText><LibButton onClick={() => setEditing({ type: 'option', id: value.id, name: value.name, priceAdjustment: Number(value.priceAdjustment) })} className="px-2 py-1 text-[#625ccb]">Sửa {value.name}</LibButton></div></div>)}</div>{recipeOptionId && selected.options.some((value) => value.id === recipeOptionId) && <RecipeEditor key={recipeOptionId} optionId={recipeOptionId}/>}<form onSubmit={(event) => void submitOption(event)} className="mt-3 grid gap-3"><label className={inputClass}>Tên lựa chọn / topping<LibInput required maxLength={100} value={option} onChange={(event) => setOption(event.target.value)}/></label><label className={inputClass}>Phụ thu (đồng)<LibInput required type="number" min="0" step="0.01" value={price} onChange={(event) => setPrice(event.target.value)}/></label><LibButton type="submit" disabled={change.isPending} className="min-h-10 rounded-lg border border-[#cbc7ef] bg-white text-xs font-semibold text-[#625ccb] disabled:opacity-50">Thêm lựa chọn</LibButton></form></div>}
      {change.error && <LibText as="p" role="alert" className="mt-3 text-xs text-red-600">{change.error.message}</LibText>}
    </div>
  </Modal>
}
