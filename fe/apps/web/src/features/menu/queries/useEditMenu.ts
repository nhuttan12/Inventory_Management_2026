import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'

export type EditMenu =
  | { type: 'category'; id: string; name: string }
  | { type: 'size'; id: string; name: string; code: string; sortOrder: number }
  | { type: 'group'; id: string; name: string; minSelections: number; maxSelections: number }
  | { type: 'option'; id: string; name: string; priceAdjustment: number }
  | { type: 'price'; id: string; itemId: string; price: number }

export function useEditMenu() {
  const client = useQueryClient()
  return useMutation({ mutationFn: async (change: EditMenu) => {
    let result
    switch (change.type) {
      case 'category': result = await api.PUT('/api/menu/categories/{id}', { params: { path: { id: change.id } }, body: { name: change.name } }); break
      case 'size': result = await api.PUT('/api/menu/sizes/{id}', { params: { path: { id: change.id } }, body: { name: change.name, code: change.code, sortOrder: change.sortOrder } }); break
      case 'group': result = await api.PUT('/api/menu/option-groups/{id}', { params: { path: { id: change.id } }, body: { name: change.name, minSelections: change.minSelections, maxSelections: change.maxSelections } }); break
      case 'option': result = await api.PUT('/api/menu/options/{id}', { params: { path: { id: change.id } }, body: { name: change.name, priceAdjustment: change.priceAdjustment } }); break
      case 'price': result = await api.PUT('/api/menu/items/{itemId}/sizes/{sizeId}/price', { params: { path: { itemId: change.itemId, sizeId: change.id } }, body: { price: change.price } }); break
    }
    if (!result.response.ok) throw result.response.status === 409 ? new Error('Thông tin đã tồn tại.') : apiError(result.error)
  }, onSuccess: () => client.invalidateQueries({ queryKey: ['menu'] }) })
}
