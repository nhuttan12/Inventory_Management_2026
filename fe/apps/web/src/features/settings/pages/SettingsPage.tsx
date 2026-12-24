import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import type { components } from '../../../shared/api/generated/schema'
import { useProducts } from '../../products/queries/useProducts'
import { Icon } from '../../../shared/components/Icon/Icon'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibText } from '../../../shared/components/LibText/LibText'
import { QueryState } from '../../../shared/components/QueryState/QueryState'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import { useShopSettings } from '../queries/useShopSettings'

type Shop = components['schemas']['ShopSettingsDto']
type Product = components['schemas']['ProductDto']
function ShopForm({ shop }: { shop: Shop }) {
  const [name, setName] = useState(shop.shopName); const [phone, setPhone] = useState(shop.phone ?? ''); const [address, setAddress] = useState(shop.address ?? '')
  const client = useQueryClient(); const toast = useToast()
  const save = useMutation({ mutationFn: async () => { const { error, response } = await api.PUT('/api/settings/shop', { body: { shopName: name.trim(), phone: phone.trim() || null, address: address.trim() || null } }); if (!response.ok) throw apiError(error) }, onSuccess: async () => { await client.invalidateQueries({ queryKey: ['settings', 'shop'] }); toast('Đã lưu thông tin quán.', 'success') } })
  const submit = (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); if (name.trim()) save.mutate() }
  return <form onSubmit={submit} className="mt-4 grid gap-3"><label className="grid gap-2 text-xs">Tên quán<LibInput required maxLength={200} value={name} onChange={(event) => setName(event.target.value)}/></label><label className="grid gap-2 text-xs">Số điện thoại<LibInput maxLength={50} value={phone} onChange={(event) => setPhone(event.target.value)}/></label><label className="grid gap-2 text-xs">Địa chỉ<LibInput maxLength={500} value={address} onChange={(event) => setAddress(event.target.value)}/></label>{save.error && <LibText role="alert" className="text-xs text-red-600">{save.error.message}</LibText>}<LibButton type="submit" disabled={save.isPending} className="min-h-10 rounded-lg bg-[#6d67d4] px-4 text-xs font-semibold text-white disabled:opacity-50">Lưu thông tin quán</LibButton></form>
}
function ThresholdRow({ item }: { item: Product }) {
  const [value, setValue] = useState(String(item.minStock)); const client = useQueryClient(); const toast = useToast()
  const save = useMutation({ mutationFn: async () => { const { error, response } = await api.PUT('/api/inventory/products/{id}/min-stock', { params: { path: { id: item.id } }, body: { expected: Number(item.minStock), value: Number(value) } }); if (!response.ok) throw apiError(error) }, onSuccess: async () => { await client.invalidateQueries({ queryKey: ['inventory', 'products'] }); toast('Đã cập nhật ngưỡng cảnh báo.', 'success') } })
  const submit = (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); if (value.trim() && Number(value) >= 0) save.mutate() }
  return <form onSubmit={submit} className="grid gap-2 border-t border-[#f0f0f4] py-3 sm:grid-cols-[minmax(0,1fr)_150px_auto] sm:items-end"><div className="min-w-0"><LibText as="strong" className="block break-words text-xs text-[#343544]">{item.name}</LibText><LibText as="p" className="mt-1 text-xs text-[#999aa8]">{item.sku} · {item.unit}</LibText></div><label className="grid gap-1 text-xs text-[#858797]">Tồn tối thiểu<LibInput type="number" min="0" step="0.001" required value={value} onChange={(event) => setValue(event.target.value)}/></label><LibButton type="submit" disabled={save.isPending || Number(value) === Number(item.minStock)} className="min-h-10 rounded-lg border border-[#dedaf8] px-4 text-xs font-semibold text-[#625ccb] disabled:opacity-50">Lưu</LibButton>{save.error && <LibText role="alert" className="text-xs text-red-600 sm:col-span-3">{save.error.message}</LibText>}</form>
}
export function SettingsPage() {
  const shop = useShopSettings()
  const products = useProducts(); const [search, setSearch] = useState('')
  const filtered = (products.data ?? []).filter((item) => `${item.name} ${item.sku}`.toLocaleLowerCase('vi').includes(search.trim().toLocaleLowerCase('vi')))
  return <section className="mx-auto max-w-[1500px] px-4 pb-12 pt-8 sm:px-8 lg:px-10"><div className="flex items-start gap-4"><div className="grid size-11 shrink-0 place-items-center rounded-xl bg-[#efedfd] text-[#6d67d4]"><Icon name="settings" size={21}/></div><div><LibText as="h1" className="text-2xl font-bold tracking-tight text-[#242535]">Cài đặt</LibText><LibText as="p" className="mt-2 text-[13px] text-[#858797]">Thông tin quán và ngưỡng cảnh báo nguyên liệu.</LibText></div></div><div className="mt-7 grid items-start gap-4 lg:grid-cols-2"><section className="rounded-xl border border-[#eceef2] bg-white p-4 sm:p-5"><LibText as="h2" className="text-sm font-semibold">Thông tin quán</LibText>{shop.isPending || shop.error ? <QueryState loading={shop.isPending} error={shop.error} onRetry={() => void shop.refetch()}/> : <ShopForm shop={shop.data}/>}</section><section className="rounded-xl border border-[#eceef2] bg-white p-4 sm:p-5"><LibText as="h2" className="text-sm font-semibold">Ngưỡng cảnh báo kho</LibText><LibText as="p" className="mt-1 text-xs leading-5 text-[#858797]">Cảnh báo khi tổng tồn nguyên liệu thấp hơn mức này.</LibText><label className="mt-4 block"><LibText className="sr-only">Tìm nguyên liệu</LibText><LibInput type="search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm nguyên liệu..."/></label>{products.isPending || products.error ? <QueryState loading={products.isPending} error={products.error} onRetry={() => void products.refetch()}/> : filtered.length ? <div className="mt-4">{filtered.map((item) => <ThresholdRow key={`${item.id}-${item.minStock}`} item={item}/>)}</div> : <LibText as="p" className="py-8 text-center text-xs text-[#858797]">Không có nguyên liệu phù hợp.</LibText>}</section></div></section>
}
