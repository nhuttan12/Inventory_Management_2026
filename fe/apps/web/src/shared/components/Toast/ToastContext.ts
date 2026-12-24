import { createContext, useContext } from 'react'
import type { ToastMessage } from './Toast'

export type ShowToast = (message: string, variant?: ToastMessage['variant']) => void
export const ToastContext = createContext<ShowToast | null>(null)
export function useToast() {
  const showToast = useContext(ToastContext)
  if (!showToast) throw new Error('useToast requires ToastProvider')
  return showToast
}
