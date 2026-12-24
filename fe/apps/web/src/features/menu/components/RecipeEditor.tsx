import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibSelect } from '../../../shared/components/LibSelect/LibSelect'
import { LibText } from '../../../shared/components/LibText/LibText'
import { useProducts } from '../../products/queries/useProducts'
import { useSession } from '../../auth/queries/useSession'

export function RecipeEditor({ sizeId, optionId }: { sizeId?: string; optionId?: string }) {
  const [productId, setProductId] = useState('')
  const [quantity, setQuantity] = useState('')
  const client = useQueryClient()
  const session = useSession()
  const products = useProducts()
  const key = ['recipe', session.data?.id, sizeId ? 'size' : 'option', sizeId ?? optionId] as const
  const query = useQuery({ queryKey: key, enabled: !!session.data && !!(sizeId || optionId), queryFn: async ({ signal }) => { const result = sizeId ? await api.GET('/api/menu/sizes/{sizeId}/recipe', { params: { path: { sizeId } }, signal }) : await api.GET('/api/menu/options/{optionId}/recipe', { params: { path: { optionId: optionId! } }, signal }); if (!result.response.ok || !result.data) throw apiError(result.error); return result.data } })
  const save = useMutation({ mutationFn: async () => { const body = { productId, quantity: Number(quantity) }; const result = sizeId ? await api.PUT('/api/menu/sizes/{sizeId}/recipe', { params: { path: { sizeId } }, body }) : await api.PUT('/api/menu/options/{optionId}/recipe', { params: { path: { optionId: optionId! } }, body }); if (!result.response.ok) throw apiError(result.error) }, onSuccess: () => { setProductId(''); setQuantity(''); return client.invalidateQueries({ queryKey: key }) } })
  const remove = useMutation({ mutationFn: async (id: string) => { const result = sizeId ? await api.DELETE('/api/menu/sizes/{sizeId}/recipe/{productId}', { params: { path: { sizeId, productId: id } } }) : await api.DELETE('/api/menu/options/{optionId}/recipe/{productId}', { params: { path: { optionId: optionId!, productId: id } } }); if (!result.response.ok) throw apiError(result.error) }, onSuccess: () => client.invalidateQueries({ queryKey: key }) })
  const submit = (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); if (productId && Number(quantity) > 0) save.mutate() }
  if (!session.data) return <LibText as="p" className="mt-3 text-xs text-[#858797]">Đăng nhập để xem và cập nhật công thức.</LibText>
  return <div className="mt-3 rounded-lg bg-[#f8f8fd] p-3"><LibText as="h4" className="text-xs font-semibold">Định lượng nguyên liệu cho một ly</LibText>{query.isPending ? <LibText as="p" className="mt-2 text-xs">Đang tải...</LibText> : query.error ? <LibText as="p" role="alert" className="mt-2 text-xs text-red-600">Không thể tải công thức hoặc bạn chưa có quyền xem.</LibText> : <div className="mt-2 grid gap-2">{query.data.map((item) => <div key={item.productId} className="flex items-center justify-between gap-2 text-xs"><LibText>{item.name} · {item.quantity} {item.unit}</LibText><LibButton onClick={() => remove.mutate(item.productId)} disabled={remove.isPending} className="px-2 py-1 text-red-600">Xóa</LibButton></div>)}</div>}<form onSubmit={submit} className="mt-3 grid gap-2"><label className="grid gap-1 text-xs">Nguyên liệu<LibSelect required value={productId} onChange={(event) => setProductId(event.target.value)}><option value="">Chọn nguyên liệu</option>{(products.data ?? []).filter((item) => item.isActive).map((item) => <option key={item.id} value={item.id}>{item.name} · {item.unit}</option>)}</LibSelect></label><label className="grid gap-1 text-xs">Số lượng theo đơn vị nguyên liệu<LibInput type="number" min="0.001" step="0.001" required value={quantity} onChange={(event) => setQuantity(event.target.value)}/></label>{(save.error || remove.error || products.error) && <LibText as="p" role="alert" className="text-xs text-red-600">Không thể cập nhật công thức. Kiểm tra dữ liệu và quyền truy cập.</LibText>}<LibButton type="submit" disabled={save.isPending} className="min-h-10 rounded-lg bg-[#6d67d4] text-xs font-semibold text-white disabled:opacity-50">Lưu định lượng</LibButton></form></div>
}
