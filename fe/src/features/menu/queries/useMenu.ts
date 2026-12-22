import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import type { components } from '../../../shared/api/generated/schema'

export type MenuItem = components['schemas']['MenuItemDto']
export type MenuMetadata = components['schemas']['MenuMetadata']
const menuKey = ['menu', 'items'] as const

export function useMenu() {
  return useQuery({ queryKey: menuKey, queryFn: async ({ signal }) => {
    const { data, error, response } = await api.GET('/api/menu/items', { signal })
    if (!response.ok || !data) throw apiError(error)
    return data
  } })
}

export function useMenuMetadata() {
  return useQuery({ queryKey: ['menu', 'metadata'], queryFn: async ({ signal }) => {
    const { data, error, response } = await api.GET('/api/menu/metadata', { signal })
    if (!response.ok || !data) throw apiError(error)
    return data
  } })
}

type MenuChange =
  | { type: 'category'; name: string }
  | { type: 'size'; code: string; name: string; sortOrder: number }
  | { type: 'group'; name: string; minSelections: number; maxSelections: number }
  | { type: 'option'; groupId: string; name: string; priceAdjustment: number }
  | { type: 'assignGroup'; id: string; groupId: string }

export function useChangeMenu() {
  const client = useQueryClient()
  return useMutation({ mutationFn: async (change: MenuChange) => {
    let result
    switch (change.type) {
      case 'category': result = await api.POST('/api/menu/categories', { body: { name: change.name } }); break
      case 'size': result = await api.POST('/api/menu/sizes', { body: { code: change.code, name: change.name, sortOrder: change.sortOrder } }); break
      case 'group': result = await api.POST('/api/menu/option-groups', { body: { name: change.name, minSelections: change.minSelections, maxSelections: change.maxSelections } }); break
      case 'option': result = await api.POST('/api/menu/options', { body: { groupId: change.groupId, name: change.name, priceAdjustment: change.priceAdjustment } }); break
      case 'assignGroup': result = await api.POST('/api/menu/items/{id}/option-groups', { params: { path: { id: change.id } }, body: { groupId: change.groupId } }); break
    }
    if (!result.response.ok || !result.data) throw apiError(result.error)
    return result.data
  }, onSuccess: () => client.invalidateQueries({ queryKey: ['menu'] }) })
}

export function useCreateMenuItem() {
  const client = useQueryClient()
  return useMutation({ mutationFn: async (body: components['schemas']['CreateMenuItem']) => {
    const { data, error, response } = await api.POST('/api/menu/items', { body })
    if (!response.ok || !data) throw apiError(error)
    return data
  }, onSuccess: () => client.invalidateQueries({ queryKey: menuKey }) })
}

export function useAssignMenuSize() {
  const client = useQueryClient()
  return useMutation({ mutationFn: async ({ id, sizeId, price }: { id: string; sizeId: string; price: number }) => {
    const { data, error, response } = await api.POST('/api/menu/items/{id}/sizes', { params: { path: { id } }, body: { sizeId, price } })
    if (!response.ok || !data) throw apiError(error)
    return data
  }, onSuccess: () => client.invalidateQueries({ queryKey: menuKey }) })
}
