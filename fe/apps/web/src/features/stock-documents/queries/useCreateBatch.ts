import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import type { components } from '../../../shared/api/generated/schema'

export function useCreateBatch() {
  const client = useQueryClient()
  return useMutation({ mutationFn: async ({ receiptId, body }: { receiptId: string; body: components['schemas']['CreateBatchRequest'] }) => {
    const { data, error, response } = await api.POST('/api/inventory/receipts/{receiptId}/batches', { params: { path: { receiptId } }, body })
    if (!response.ok || !data) throw apiError(error)
    return data
  }, onSuccess: () => client.invalidateQueries({ queryKey: ['inventory', 'receipts'] }) })
}
