import { LibSelect } from '../../../shared/components/LibSelect/LibSelect'
import { useMemo, useState, type FormEvent } from 'react'
import { Icon } from '../../../shared/components/Icon/Icon'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibLabel } from '../../../shared/components/LibLabel/LibLabel'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { QueryState } from '../../../shared/components/QueryState/QueryState'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import { MenuItemDetail } from '../components/MenuItemDetail'
import { MenuSettingsModal } from '../components/MenuSettingsModal'
import { formatPrice } from '../../../shared/format/formatPrice'
import { useCreateMenuItem, useMenu, useMenuMetadata } from '../queries/useMenu'
import { DrinkImage } from '../components/DrinkImage'

export function MenuPage({ initialItemId }: { initialItemId?: string }) {
  const menu = useMenu()
  const metadata = useMenuMetadata()
  const create = useCreateMenuItem()
  const toast = useToast()
  const [search, setSearch] = useState('')
  const [category, setCategory] = useState('all')
  const [selectedId, setSelectedId] = useState<string | undefined>(initialItemId)
  const [creating, setCreating] = useState(false)
  const [settings, setSettings] = useState(false)
  const [name, setName] = useState('')
  const [code, setCode] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [description, setDescription] = useState('')
  const items = useMemo(() => menu.data ?? [], [menu.data])
  const categories = metadata.data?.categories.filter((value) => value.isActive) ?? []
  const sizes = metadata.data?.sizes.filter((value) => value.isActive) ?? []
  const normalized = search.trim().toLocaleLowerCase('vi')
  const filtered = items.filter((item) => (category === 'all' || item.categoryId === category) && `${item.name} ${item.code}`.toLocaleLowerCase('vi').includes(normalized))
  const selected = items.find((item) => item.id === selectedId)
  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!name.trim() || !code.trim() || !categories.some((value) => value.id === categoryId)) return
    try {
      const created = await create.mutateAsync({ categoryId, name: name.trim(), code: code.trim(), description: description.trim() || null })
      setCreating(false); setName(''); setCode(''); setDescription(''); setCategoryId(''); setSelectedId(created.id)
      toast('Đã thêm món. Hãy bổ sung size và giá.', 'success')
    } catch { /* Hiển thị lỗi trong biểu mẫu. */ }
  }
  if (menu.isPending || menu.error || metadata.isPending || metadata.error) return <QueryState loading={menu.isPending || metadata.isPending} error={menu.error || metadata.error} onRetry={() => { void menu.refetch(); void metadata.refetch() }}/>
  return <section className="mx-auto max-w-[1500px] px-4 pb-12 pt-8 sm:px-8 lg:px-10">
    <div className="flex flex-wrap items-start gap-4"><div className="grid size-11 shrink-0 place-items-center rounded-xl bg-[#efedfd] text-[#6d67d4]"><Icon name="coffee" size={21}/></div><div><LibText as="h1" className="text-2xl font-bold tracking-tight text-[#242535]">Thực đơn</LibText><LibText as="p" className="mt-2 text-[13px] text-[#858797]">Quản lý món nước, size và các lựa chọn đi kèm.</LibText></div><div className="ml-auto flex flex-wrap gap-2"><LibButton onClick={() => setSettings(true)} className="min-h-10 rounded-lg border border-[#e9eaf0] bg-white px-4 text-sm font-semibold text-[#625ccb]">Phân loại</LibButton><LibButton onClick={() => { create.reset(); setCreating(true) }} disabled={!categories.length} className="min-h-10 rounded-lg bg-[#6d67d4] px-4 text-sm font-semibold text-white disabled:opacity-50">+ Thêm món</LibButton></div></div>
    <div className="mt-7 grid grid-cols-3 gap-2 sm:gap-3"><div className="min-w-0 rounded-xl border border-[#eceef2] bg-white p-3 sm:p-4"><LibText as="p" className="text-xs text-[#858797]">Tổng món</LibText><LibText as="p" className="mt-2 text-2xl font-bold text-[#242535]">{items.length}</LibText></div><div className="min-w-0 rounded-xl border border-[#eceef2] bg-white p-3 sm:p-4"><LibText as="p" className="text-xs text-[#858797]">Đang bán</LibText><LibText as="p" className="mt-2 text-2xl font-bold text-[#242535]">{items.filter((item) => item.isActive).length}</LibText></div><div className="min-w-0 rounded-xl border border-[#eceef2] bg-white p-3 sm:p-4"><LibText as="p" className="text-xs text-[#858797]">Nhóm món</LibText><LibText as="p" className="mt-2 text-2xl font-bold text-[#242535]">{categories.length}</LibText></div></div>
    <div className="mt-6 rounded-xl border border-[#eceef2] bg-white p-4 sm:p-5"><div className="flex flex-wrap items-center justify-between gap-3"><div><LibText as="h2" className="text-sm font-semibold text-[#343544]">Danh sách món</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">{filtered.length} món</LibText></div><label className="w-full sm:w-64"><LibText className="sr-only">Tìm món</LibText><LibInput type="search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm món hoặc mã món..."/></label></div>
      <div className="mt-4 flex gap-2 overflow-x-auto pb-1" aria-label="Lọc nhóm món"><LibButton aria-pressed={category === 'all'} onClick={() => setCategory('all')} className={`min-h-9 shrink-0 rounded-lg px-3 text-xs font-medium ${category === 'all' ? 'bg-[#efedfd] text-[#625ccb]' : 'text-[#77798b] hover:bg-[#f8f8fd]'}`}>Tất cả</LibButton>{categories.map((value) => <LibButton key={value.id} aria-pressed={category === value.id} onClick={() => setCategory(value.id)} className={`min-h-9 shrink-0 rounded-lg px-3 text-xs font-medium ${category === value.id ? 'bg-[#efedfd] text-[#625ccb]' : 'text-[#77798b] hover:bg-[#f8f8fd]'}`}>{value.name}</LibButton>)}</div>
      {filtered.length ? <div className="mt-4 grid grid-cols-2 gap-2 sm:gap-3">{filtered.map((item) => { const prices = item.sizes.filter((size) => size.isActive).map((size) => Number(size.price)); return <LibButton key={item.id} onClick={() => setSelectedId(item.id)} className="group flex min-w-0 flex-col items-stretch rounded-xl border border-[#eeeff4] p-3 text-left transition-colors hover:border-[#c9c5f0] hover:bg-[#faf9ff] sm:p-4"><div className="flex flex-wrap items-start justify-between gap-2"><DrinkImage itemId={item.id} category={item.categoryName} className="h-20 w-16"/><LibLabel type={item.isActive ? 'completed' : 'neutral'}>{item.isActive ? 'Đang bán' : 'Ngừng bán'}</LibLabel></div><LibText as="strong" className="mt-4 line-clamp-2 break-words text-sm font-semibold text-[#343544]">{item.name}</LibText><LibText as="p" className="mt-1 break-all text-xs leading-5 text-[#999aa8]">{item.categoryName} · {item.code}</LibText><LibText as="p" className="mt-auto pt-3 text-xs font-semibold text-[#625ccb]">{prices.length ? `${prices.length > 1 ? 'Từ ' : ''}${formatPrice(Math.min(...prices))}` : 'Chưa có giá'}</LibText></LibButton> })}</div> : <LibText as="p" role="status" className="py-14 text-center text-sm text-[#858797]">{items.length ? 'Không tìm thấy món phù hợp.' : 'Chưa có món trong thực đơn.'}</LibText>}
    </div>
    {selected && <MenuItemDetail key={selected.id} item={selected} sizes={sizes} groups={metadata.data?.optionGroups ?? []} categories={metadata.data?.categories ?? []} onClose={() => setSelectedId(undefined)}/>}
    {settings && metadata.data && <MenuSettingsModal data={metadata.data} onClose={() => setSettings(false)}/>}
    <Modal open={creating} title="Thêm món" onClose={() => setCreating(false)}><form onSubmit={(event) => void submit(event)} className="mt-5 grid gap-4"><label className="grid gap-2 text-sm text-[#343544]">Tên món<LibInput required maxLength={200} value={name} onChange={(event) => setName(event.target.value)} placeholder="Ví dụ: Cà phê sữa"/></label><label className="grid gap-2 text-sm text-[#343544]">Mã món<LibInput required maxLength={50} value={code} onChange={(event) => setCode(event.target.value)} placeholder="Ví dụ: CF001"/></label><label className="grid gap-2 text-sm text-[#343544]">Nhóm món<LibSelect required value={categoryId} onChange={(event) => setCategoryId(event.target.value)} className="min-h-10 rounded-lg border border-[#e9eaf0] bg-white px-3 text-xs"><option value="">Chọn nhóm món</option>{categories.map((value) => <option key={value.id} value={value.id}>{value.name}</option>)}</LibSelect></label><label className="grid gap-2 text-sm text-[#343544]">Mô tả <LibInput maxLength={1000} value={description} onChange={(event) => setDescription(event.target.value)} placeholder="Không bắt buộc"/></label><LibText as="p" className="text-xs leading-5 text-[#858797]">Sau khi thêm món, bạn có thể bổ sung size và giá trong phần chi tiết.</LibText>{create.error && <LibText as="p" role="alert" className="text-xs text-red-600">{create.error.message}</LibText>}<LibButton type="submit" disabled={create.isPending} className="min-h-11 rounded-lg bg-[#6d67d4] px-4 text-sm font-semibold text-white disabled:opacity-50">{create.isPending ? 'Đang lưu...' : 'Thêm món'}</LibButton></form></Modal>
  </section>
}
