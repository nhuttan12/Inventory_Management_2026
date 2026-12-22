import { useQuery } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'

export function useStaff(userId?: string) {
  return useQuery({ queryKey: ['staff', userId], enabled: Boolean(userId), retry: false, queryFn: async ({ signal }) => {
    const { data, error, response } = await api.GET('/api/staff', { signal })
    if (response.status === 401) throw new Error('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.')
    if (response.status === 403) throw new Error('Tài khoản không có quyền xem nhân viên.')
    if (!response.ok || !data) throw apiError(error)
    return data
  } })
}
