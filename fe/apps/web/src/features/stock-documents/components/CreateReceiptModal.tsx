import { useState, type FormEvent } from 'react'
import { useSession } from '../../auth/queries/useSession'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import { useCreateReceipt } from '../queries/useCreateReceipt'

const localDate = () => { const date = new Date(); return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}` }

export function CreateReceiptModal({ onClose, onCreated }: { onClose: () => void; onCreated: (id: string) => void }) {
  const session = useSession()
  const create = useCreateReceipt()
  const toast = useToast()
  const [receiptNo, setReceiptNo] = useState('')
  const [supplierName, setSupplierName] = useState('')
  const [receiptDate, setReceiptDate] = useState(localDate)
  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!session.data || !receiptNo.trim() || !receiptDate) return
    try { const result = await create.mutateAsync({ receiptNo: receiptNo.trim(), supplierName: supplierName.trim() || null, receiptDate, createdByUserId: session.data.id }); onCreated(result.id); toast('Đã tạo phiếu nhập.', 'success') } catch { /* Hiển thị lỗi trong biểu mẫu. */ }
  }
  return <Modal open title="Tạo phiếu nhập" onClose={onClose}><form onSubmit={(event) => void submit(event)} className="mt-5 grid gap-4"><label className="grid gap-2 text-sm text-[#343544]">Mã phiếu<LibInput required maxLength={50} value={receiptNo} onChange={(event) => setReceiptNo(event.target.value)} placeholder="Ví dụ: PN001"/></label><label className="grid gap-2 text-sm text-[#343544]">Nhà cung cấp<LibInput maxLength={200} value={supplierName} onChange={(event) => setSupplierName(event.target.value)} placeholder="Không bắt buộc"/></label><label className="grid gap-2 text-sm text-[#343544]">Ngày lập phiếu<LibInput type="date" required value={receiptDate} onChange={(event) => setReceiptDate(event.target.value)} className="min-h-10 rounded-lg border border-[#e9eaf0] bg-[#fafafd] px-3 text-xs text-[#343544]"/></label><LibText as="p" className="text-xs leading-5 text-[#858797]">Tạo phiếu chưa làm tăng tồn kho. Tồn chỉ thay đổi khi xác nhận đợt nhập.</LibText>{!session.data && <LibText as="p" role="status" className="text-xs text-[#858797]">Đăng nhập để tạo phiếu.</LibText>}{create.error && <LibText as="p" role="alert" className="text-xs text-red-600">{create.error.message}</LibText>}<LibButton type="submit" disabled={!session.data || create.isPending} className="min-h-11 rounded-lg bg-[#6d67d4] text-sm font-semibold text-white disabled:opacity-50">{create.isPending ? 'Đang lưu...' : 'Tạo phiếu'}</LibButton></form></Modal>
}
