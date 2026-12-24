import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import type { components } from '../../../shared/api/generated/schema'

const sessionKey = ['auth', 'session'] as const
const requestHeaders = { 'X-Requested-With': 'XMLHttpRequest' }

export function useSession() {
  return useQuery({ queryKey: sessionKey, retry: false, staleTime: 60_000, refetchInterval: 60_000, queryFn: async ({ signal }) => {
    const { data, error, response } = await api.GET('/api/auth/me', { signal })
    if (response.status === 401) return null
    if (!response.ok || !data) throw apiError(error)
    return data
  } })
}

export function useLogin() {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: async (body: components['schemas']['LoginRequest']) => {
    const { data, error, response } = await api.POST('/api/auth/login', { body, headers: requestHeaders })
    if (response.status === 401) throw new Error('Tên đăng nhập hoặc mật khẩu không đúng.')
    if (response.status === 429) throw new Error('Bạn thử đăng nhập quá nhiều lần. Vui lòng thử lại sau.')
    if (!response.ok || !data) throw apiError(error)
    return data
  }, onSuccess: (user) => { for (const key of ['staff', 'sales', 'recipe', 'stock', 'inventory', 'menu', 'settings', 'search', 'notifications']) queryClient.removeQueries({ queryKey: [key] }); queryClient.setQueryData(sessionKey, user); void queryClient.invalidateQueries({ queryKey: ['inventory'] }); void queryClient.invalidateQueries({ queryKey: ['menu'] }) } })
}

export function useLogout() {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: async () => {
    const { error, response } = await api.POST('/api/auth/logout', { headers: requestHeaders })
    if (!response.ok) throw apiError(error)
  }, onSuccess: () => { for (const key of ['staff', 'sales', 'recipe', 'stock', 'inventory', 'menu', 'settings', 'search', 'notifications']) queryClient.removeQueries({ queryKey: [key] }); queryClient.setQueryData(sessionKey, null) } })
}
