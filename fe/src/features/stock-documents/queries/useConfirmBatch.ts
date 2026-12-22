import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'

export function useConfirmBatch() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: async ({ receiptId, batchId }: { receiptId: string; batchId: string }) => {
      const { data, error, response } = await api.POST('/api/inventory/receipts/{receiptId}/batches/{batchId}/confirm', { params: { path: { receiptId, batchId } } })
      if (!response.ok || !data) throw apiError(error)
      return data
    },
    onSuccess: () => client.invalidateQueries({ queryKey: ['inventory'] }),
  })
}
