import { useQuery } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'

export function useGlobalSearch(query: string, enabled: boolean) {
  const normalized = query.trim()
  return useQuery({ queryKey: ['search', normalized], enabled: enabled && normalized.length > 0 && normalized.length <= 100, retry: false, queryFn: async ({ signal }) => {
    const { data, error, response } = await api.GET('/api/search', { params: { query: { q: normalized } }, signal })
    if (!response.ok || !data) throw response.status === 403 ? new Error('Bạn không có quyền tìm kiếm dữ liệu.') : apiError(error)
    return data
  } })
}
