import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import type { components } from '../../../shared/api/generated/schema'

export function useIssues() {
  return useQuery({ queryKey: ['inventory', 'issues'], queryFn: async ({ signal }) => {
    const { data, error, response } = await api.GET('/api/inventory/issues', { signal })
    if (!response.ok || !data) throw apiError(error)
    return data
  } })
}

export function useConfirmIssue() {
  const client = useQueryClient()
  return useMutation({ mutationFn: async (issueId: string) => {
    const { data, error, response } = await api.POST('/api/inventory/issues/{issueId}/confirm', { params: { path: { issueId } } })
    if (!response.ok || !data) throw apiError(error)
    return data
  }, onSuccess: () => client.invalidateQueries({ queryKey: ['inventory'] }) })
}

export function useCreateIssue() {
  const client = useQueryClient()
  return useMutation({ mutationFn: async (body: components['schemas']['CreateIssueRequest']) => {
    const { data, error, response } = await api.POST('/api/inventory/issues', { body })
    if (!response.ok || !data) throw apiError(error)
    return data
  }, onSuccess: () => client.invalidateQueries({ queryKey: ['inventory', 'issues'] }) })
}
