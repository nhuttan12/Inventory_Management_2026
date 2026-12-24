import createClient from 'openapi-fetch'
import type { paths } from './generated/schema'

export const api = createClient<paths>({ baseUrl: '', headers: { 'X-Requested-With': 'XMLHttpRequest' } })

export function apiError(error: unknown): Error {
  if (error && typeof error === 'object') {
    if ('title' in error && typeof error.title === 'string') return new Error(error.title)
    if ('message' in error && typeof error.message === 'string') return new Error(error.message)
  }
  return new Error('Không thể tải dữ liệu. Vui lòng thử lại.')
}
