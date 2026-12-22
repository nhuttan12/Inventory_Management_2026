import { useState, type FormEvent } from 'react'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import { formatPrice } from '../../../shared/format/formatPrice'
import { useChangeMenu, type MenuMetadata } from '../queries/useMenu'
import { RecipeEditor } from './RecipeEditor'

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
      <div className="flex flex-wrap gap-2">{([{ key: 'category', label: 'Nhóm món' }, { key: 'size', label: 'Size' }, { key: 'group', label: 'Tùy chọn & topping' }] as const).map((value) => <LibButton key={value.key} aria-pressed={tab === value.key} onClick={() => { setTab(value.key); setName(''); change.reset() }} className={`rounded-lg px-3 py-2 text-xs font-medium ${tab === value.key ? 'bg-[#efedfd] text-[#625ccb]' : 'bg-[#f8f8fb] text-[#77798b]'}`}>{value.label}</LibButton>)}</div>
      <div className="mt-4 flex flex-wrap gap-2">{tab === 'category' && data.categories.map((v) => <LibText key={v.id} className="rounded-lg bg-[#f5f5fa] px-3 py-2 text-xs">{v.name}</LibText>)}{tab === 'size' && data.sizes.map((v) => <LibText key={v.id} className="rounded-lg bg-[#f5f5fa] px-3 py-2 text-xs">{v.name} ({v.code})</LibText>)}{tab === 'group' && groups.map((v) => <LibButton key={v.id} onClick={() => setGroupId(v.id)} aria-pressed={groupId === v.id} className={`rounded-lg px-3 py-2 text-xs ${groupId === v.id ? 'bg-[#efedfd] text-[#625ccb]' : 'bg-[#f5f5fa]'}`}>{v.name}</LibButton>)}</div>
      <form onSubmit={(event) => void submit(event)} className="mt-5 grid gap-3 rounded-xl border border-[#ececf3] p-4"><LibText as="h3" className="text-sm font-semibold">{tab === 'category' ? 'Thêm nhóm món' : tab === 'size' ? 'Thêm size' : 'Thêm nhóm tùy chọn'}</LibText><label className={inputClass}>Tên<LibInput required maxLength={tab === 'category' ? 200 : 100} value={name} onChange={(event) => setName(event.target.value)} /></label>{tab === 'size' && <label className={inputClass}>Mã size<LibInput required maxLength={50} value={code} onChange={(event) => setCode(event.target.value)} placeholder="Ví dụ: M" /></label>}{tab === 'group' && <div className="grid grid-cols-2 gap-3"><label className={inputClass}>Chọn ít nhất<LibInput type="number" min="0" required value={min} onChange={(event) => setMin(event.target.value)}/></label><label className={inputClass}>Chọn nhiều nhất<LibInput type="number" min="1" required value={max} onChange={(event) => setMax(event.target.value)}/></label></div>}<LibButton type="submit" disabled={change.isPending} className="min-h-10 rounded-lg bg-[#6d67d4] px-4 text-xs font-semibold text-white disabled:opacity-50">{change.isPending ? 'Đang lưu...' : 'Thêm'}</LibButton></form>
      {tab === 'group' && selected && <div className="mt-4 rounded-xl bg-[#f8f8fd] p-4"><LibText as="h3" className="text-sm font-semibold">{selected.name} · chọn {selected.minSelections}–{selected.maxSelections}</LibText><div className="mt-2 grid gap-2">{selected.options.map((value) => <div key={value.id} className="flex justify-between gap-2 text-xs text-[#666877]"><LibButton onClick={() => setRecipeOptionId(recipeOptionId === value.id ? '' : value.id)} className="text-left font-medium text-[#625ccb]">{value.name}</LibButton><LibText>+{formatPrice(value.priceAdjustment)}</LibText></div>)}</div>{recipeOptionId && selected.options.some((value) => value.id === recipeOptionId) && <RecipeEditor key={recipeOptionId} optionId={recipeOptionId}/>}<form onSubmit={(event) => void submitOption(event)} className="mt-3 grid gap-3"><label className={inputClass}>Tên lựa chọn / topping<LibInput required maxLength={100} value={option} onChange={(event) => setOption(event.target.value)}/></label><label className={inputClass}>Phụ thu (đồng)<LibInput required type="number" min="0" step="0.01" value={price} onChange={(event) => setPrice(event.target.value)}/></label><LibButton type="submit" disabled={change.isPending} className="min-h-10 rounded-lg border border-[#cbc7ef] bg-white text-xs font-semibold text-[#625ccb] disabled:opacity-50">Thêm lựa chọn</LibButton></form></div>}
      {change.error && <LibText as="p" role="alert" className="mt-3 text-xs text-red-600">{change.error.message}</LibText>}
    </div>
  </Modal>
}
