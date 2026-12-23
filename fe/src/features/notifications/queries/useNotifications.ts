import { useEffect } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'

export function useNotifications(userId?: string) {
  return useQuery({ queryKey: ['notifications', userId], enabled: !!userId, retry: false, queryFn: async ({ signal }) => {
    const { data, error, response } = await api.GET('/api/notifications', { signal })
    if (!response.ok || !data) throw response.status === 403 ? new Error('Bạn không có quyền xem thông báo kho.') : apiError(error)
    return data
  } })
}
export function useMarkNotificationRead(userId?: string) {
  const client = useQueryClient()
  return useMutation({ mutationFn: async (id: string) => {
    const { error, response } = await api.PUT('/api/notifications/{id}/read', { params: { path: { id } } })
    if (!response.ok) throw apiError(error)
  }, onSuccess: () => client.invalidateQueries({ queryKey: ['notifications', userId] }) })
}
export function useNotificationSocket(userId?: string, enabled = false) {
  const client = useQueryClient()
  useEffect(() => {
    if (!userId || !enabled) return
    let active = true; let socket: WebSocket | undefined; let timer: number | undefined; let attempts = 0
    const connect = () => {
      if (!active) return
      socket = new WebSocket(`${window.location.protocol === 'https:' ? 'wss:' : 'ws:'}//${window.location.host}/api/notifications/socket`)
      socket.onopen = () => { attempts = 0; void client.invalidateQueries({ queryKey: ['notifications', userId] }) }
      socket.onmessage = (event) => { if (event.data === 'changed') void client.invalidateQueries({ queryKey: ['notifications', userId] }) }
      socket.onclose = () => { if (active) { const delay = Math.min(30000, 1000 * 2 ** Math.min(attempts++, 5)); timer = window.setTimeout(connect, delay) } }
      socket.onerror = () => socket?.close()
    }
    connect()
    return () => { active = false; if (timer !== undefined) window.clearTimeout(timer); socket?.close() }
  }, [client, userId, enabled])
}
