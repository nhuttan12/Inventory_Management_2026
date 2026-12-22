import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import type { components } from '../../../shared/api/generated/schema'

export function useCreateProduct() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: components['schemas']['SaveProductRequest']) => {
      const { data, error, response } = await api.POST('/api/inventory/products', { body })
      if (!response.ok || !data) throw apiError(error)
      return data
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['inventory', 'products'] }),
  })
}
