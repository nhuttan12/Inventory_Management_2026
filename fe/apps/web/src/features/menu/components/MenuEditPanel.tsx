import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibChoice } from '../../../shared/components/LibChoice/LibChoice'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibSelect } from '../../../shared/components/LibSelect/LibSelect'
import { LibText } from '../../../shared/components/LibText/LibText'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import type { MenuItem, MenuMetadata } from '../queries/useMenu'
import { DrinkImage } from './DrinkImage'

export function MenuEditPanel({ item, categories, onDone }: { item: MenuItem; categories: MenuMetadata['categories']; onDone: () => void }) {
  const [name, setName] = useState(item.name); const [code, setCode] = useState(item.code)
  const [categoryId, setCategoryId] = useState(item.categoryId); const [description, setDescription] = useState(item.description ?? '')
  const [active, setActive] = useState(item.isActive); const [file, setFile] = useState<File | null>(null)
  const client = useQueryClient(); const toast = useToast()
  const save = useMutation({ mutationFn: async () => { const { error, response } = await api.PUT('/api/menu/items/{id}', { params: { path: { id: item.id } }, body: { categoryId, code: code.trim(), name: name.trim(), description: description.trim() || null, isActive: active } }); if (!response.ok) throw apiError(error) }, onSuccess: async () => { await client.invalidateQueries({ queryKey: ['menu', 'items'] }); toast('Đã cập nhật món.', 'success'); onDone() } })
  const image = useMutation({ mutationFn: async (remove: boolean) => {
    if (!remove && (!file || !['image/png', 'image/jpeg', 'image/webp'].includes(file.type) || file.size > 3_000_000)) throw new Error('Chọn ảnh PNG, JPEG hoặc WebP nhỏ hơn 3 MB.')
    const response = await fetch(`/api/menu/items/${item.id}/image`, { method: remove ? 'DELETE' : 'PUT', headers: { 'X-Requested-With': 'XMLHttpRequest', ...(!remove && file ? { 'Content-Type': file.type } : {}) }, ...(!remove && file ? { body: file } : {}) })
    if (!response.ok) throw new Error('Không thể lưu ảnh. Kiểm tra quyền và định dạng file.')
  }, onSuccess: () => { client.setQueryData<number>(['menu', 'image-version', item.id], (version = 0) => version + 1); setFile(null); toast('Đã cập nhật ảnh món.', 'success') } })
  const submit = (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); if (name.trim() && code.trim() && categoryId) save.mutate() }
  return <div className="mt-4"><form onSubmit={submit} className="grid gap-3"><label className="grid gap-1 text-xs">Tên món<LibInput required maxLength={200} value={name} onChange={(event) => setName(event.target.value)}/></label><label className="grid gap-1 text-xs">Mã món<LibInput required maxLength={50} value={code} onChange={(event) => setCode(event.target.value)}/></label><label className="grid gap-1 text-xs">Nhóm món<LibSelect required value={categoryId} onChange={(event) => setCategoryId(event.target.value)}>{categories.filter((entry) => entry.isActive).map((entry) => <option key={entry.id} value={entry.id}>{entry.name}</option>)}</LibSelect></label><label className="grid gap-1 text-xs">Mô tả<LibInput maxLength={1000} value={description} onChange={(event) => setDescription(event.target.value)}/></label><label className="flex min-h-9 items-center gap-2 text-xs"><LibChoice type="checkbox" checked={active} onChange={(event) => setActive(event.target.checked)}/>Đang bán</label>{save.error && <LibText role="alert" className="text-xs text-red-600">{save.error.message}</LibText>}<div className="flex justify-end gap-2"><LibButton onClick={onDone} className="px-3 py-2 text-xs">Hủy</LibButton><LibButton type="submit" disabled={save.isPending} className="rounded-lg bg-[#6d67d4] px-3 py-2 text-xs font-semibold text-white disabled:opacity-50">Lưu thông tin</LibButton></div></form><div className="mt-5 grid gap-3 border-t border-[#eeeef4] pt-4"><LibText as="h4" className="text-sm font-semibold">Ảnh món</LibText><DrinkImage itemId={item.id} category={item.categoryName} className="h-24 w-20"/><label className="grid gap-1 text-xs">Ảnh PNG, JPEG hoặc WebP, tối đa 3 MB<LibInput type="file" accept="image/png,image/jpeg,image/webp" onChange={(event) => setFile(event.target.files?.[0] ?? null)}/></label>{image.error && <LibText role="alert" className="text-xs text-red-600">{image.error.message}</LibText>}<div className="flex flex-wrap gap-2"><LibButton disabled={!file || image.isPending} onClick={() => image.mutate(false)} className="rounded-lg bg-[#efedfd] px-3 py-2 text-xs font-semibold text-[#625ccb] disabled:opacity-50">Tải ảnh lên</LibButton><LibButton disabled={image.isPending} onClick={() => image.mutate(true)} className="rounded-lg border border-[#eeeef4] px-3 py-2 text-xs text-[#b65b55]">Xóa ảnh riêng</LibButton></div></div></div>
}
