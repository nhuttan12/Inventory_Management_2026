import { useQuery } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'

export function useSalesOrders(userId?: string) {
  return useQuery({ queryKey: ['sales', 'orders', userId], enabled: !!userId, queryFn: async ({ signal }) => {
    const { data, error, response } = await api.GET('/api/sales/orders', { signal })
    if (!response.ok || !data) throw apiError(error)
    return data
  } })
}
