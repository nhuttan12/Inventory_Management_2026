import { useQuery } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'

export function useReceipts() {
  return useQuery({ queryKey: ['inventory', 'receipts'], queryFn: async ({ signal }) => {
    const { data, error, response } = await api.GET('/api/inventory/receipts', { signal })
    if (!response.ok || !data) throw apiError(error)
    return data
  } })
}
