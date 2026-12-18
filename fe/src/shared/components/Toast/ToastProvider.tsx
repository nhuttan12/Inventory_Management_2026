import { useCallback, useRef, useState, type ReactNode } from 'react'
import { Toast, type ToastMessage } from './Toast'
import { ToastContext, type ShowToast } from './ToastContext'

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<ToastMessage[]>([])
  const nextId = useRef(0)
  const dismiss = useCallback((id: number) => setToasts((current) => current.filter((toast) => toast.id !== id)), [])
  const showToast = useCallback<ShowToast>((message, variant = 'info') => {
    setToasts((current) => [...current, { id: ++nextId.current, message, variant }])
  }, [])
  return <ToastContext.Provider value={showToast}>{children}<div className="pointer-events-none fixed right-4 bottom-4 z-[100] grid w-[min(360px,calc(100vw-32px))] gap-2 sm:right-6 sm:bottom-6">{toasts.map((toast) => <Toast key={toast.id} toast={toast} onClose={dismiss}/>)}</div></ToastContext.Provider>
}
