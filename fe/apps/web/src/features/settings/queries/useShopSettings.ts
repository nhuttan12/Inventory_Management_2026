import { useQuery } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'

export function useShopSettings(enabled = true) {
  return useQuery({ queryKey: ['settings', 'shop'], enabled, queryFn: async ({ signal }) => { const { data, error, response } = await api.GET('/api/settings/shop', { signal }); if (!response.ok || !data) throw apiError(error); return data } })
}
