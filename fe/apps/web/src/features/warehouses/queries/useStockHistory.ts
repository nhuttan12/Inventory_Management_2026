import { useQuery } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'

export function useStockHistory(userId?: string) {
  return useQuery({ queryKey: ['stock', 'history', userId], enabled: !!userId, queryFn: async ({ signal }) => { const { data, error, response } = await api.GET('/api/inventory/movements', { signal }); if (!response.ok || !data) throw apiError(error); return data } })
}
