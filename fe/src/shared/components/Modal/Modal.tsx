import { useEffect, useId, useRef, type ReactNode } from 'react'
import { LibText } from '../LibText/LibText'
import { LibButton } from '../LibButton/LibButton'

type ModalProps = { open: boolean; title: string; onClose: () => void; children: ReactNode }

export function Modal({ open, title, onClose, children }: ModalProps) {
  const dialog = useRef<HTMLDialogElement>(null)
  const titleId = useId()

  useEffect(() => {
    const element = dialog.current
    if (!element) return
    if (open && !element.open) element.showModal()
    if (!open && element.open) element.close()
  }, [open])

  return <dialog ref={dialog} className="shared-modal m-auto max-h-[calc(100dvh-32px)] w-[min(440px,calc(100%-32px))] max-w-none overflow-visible border-0 bg-transparent p-0 text-[#242535] backdrop:bg-[#1d1e30]/40" aria-labelledby={titleId} onCancel={(event) => { event.preventDefault(); onClose() }} onClick={(event) => { if (event.target === event.currentTarget) onClose() }}>
    <div className="modal-content max-h-[calc(100dvh-32px)] overflow-auto rounded-2xl border border-[#ececf3] bg-white p-[25px] shadow-[0_20px_65px_#23213d26]">
      <div className="flex items-center justify-between gap-3"><LibText as="h2" id={titleId} className="text-lg font-semibold tracking-tight">{title}</LibText><LibButton className="grid size-[34px] place-items-center rounded-lg bg-[#f7f7fa] text-[22px] text-[#747585] hover:bg-[#eeeef5]" onClick={onClose} aria-label="Đóng">×</LibButton></div>
      {children}
    </div>
  </dialog>
}
