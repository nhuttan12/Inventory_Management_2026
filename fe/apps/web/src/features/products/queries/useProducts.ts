import { useQuery } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'

export function useProducts() {
  return useQuery({ queryKey: ['inventory', 'products'], queryFn: async ({ signal }) => {
    const { data, error, response } = await api.GET('/api/inventory/products', { signal })
    if (!response.ok || !data) throw apiError(error)
    return data
  } })
}
