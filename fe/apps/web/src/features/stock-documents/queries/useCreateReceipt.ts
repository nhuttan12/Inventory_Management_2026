import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import type { components } from '../../../shared/api/generated/schema'

export function useCreateReceipt() {
  const client = useQueryClient()
  return useMutation({ mutationFn: async (body: components['schemas']['CreateReceiptRequest']) => {
    const { data, error, response } = await api.POST('/api/inventory/receipts', { body })
    if (!response.ok || !data) throw apiError(error)
    return data
  }, onSuccess: () => client.invalidateQueries({ queryKey: ['inventory', 'receipts'] }) })
}
