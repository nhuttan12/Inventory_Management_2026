import { useEffect } from 'react'
import { LibButton } from '../LibButton/LibButton'
import { LibText } from '../LibText/LibText'

export type ToastMessage = { id: number; message: string; variant?: 'info' | 'success' | 'error' }
export function Toast({ toast, onClose }: { toast: ToastMessage; onClose: (id: number) => void }) {
  useEffect(() => { const timer = window.setTimeout(() => onClose(toast.id), 5000); return () => window.clearTimeout(timer) }, [toast.id, onClose])
  return <div className={`pointer-events-auto flex items-center gap-2.5 rounded-xl border bg-white px-3.5 py-3 text-[13px] leading-relaxed text-[#4a4a5c] shadow-[0_12px_36px_#22213a1c] ${toast.variant === 'error' ? 'border-red-200' : 'border-[#e5e5f1]'}`} role={toast.variant === 'error' ? 'alert' : 'status'}><LibText className={`grid size-[25px] shrink-0 place-items-center rounded-md ${toast.variant === 'error' ? 'bg-red-50 text-red-600' : 'bg-[#f0effd] text-[#6b65cc]'}`} aria-hidden="true">{toast.variant === 'error' ? '!' : '✳'}</LibText><LibText>{toast.message}</LibText><LibButton className="ml-auto px-1 text-xl text-[#9293a0]" aria-label="Đóng thông báo" onClick={() => onClose(toast.id)}>×</LibButton></div>
}
