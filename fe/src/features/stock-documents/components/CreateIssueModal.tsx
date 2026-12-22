import { LibSelect } from '../../../shared/components/LibSelect/LibSelect'
import { useState, type FormEvent } from 'react'
import { useSession } from '../../auth/queries/useSession'
import { useStock } from '../../warehouses/queries/useStock'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import { useCreateIssue } from '../queries/useIssues'

type Row = { key: string; lotProductId: string; quantity: string }
const makeRow = (): Row => ({ key: crypto.randomUUID(), lotProductId: '', quantity: '' })
const localDate = () => { const date = new Date(); return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}` }

export function CreateIssueModal({ onClose, onCreated }: { onClose: () => void; onCreated: (id: string) => void }) {
  const session = useSession(); const stock = useStock(); const create = useCreateIssue(); const toast = useToast()
  const [number, setNumber] = useState(''); const [recipient, setRecipient] = useState(''); const [date, setDate] = useState(localDate)
  const [rows, setRows] = useState<Row[]>(() => [makeRow()]); const [message, setMessage] = useState('')
  const available = (stock.data ?? []).filter((item) => Number(item.quantity) > 0)
  const change = (key: string, patch: Partial<Row>) => setRows((values) => values.map((value) => value.key === key ? { ...value, ...patch } : value))
  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!session.data || !number.trim() || !date) return
    const seen = new Set<string>()
    for (const row of rows) {
      const item = available.find((value) => value.lotProductId === row.lotProductId); const quantity = Number(row.quantity)
      if (!item || !/^\d+(\.\d{1,3})?$/.test(row.quantity.trim()) || quantity <= 0 || quantity > Number(item.quantity)) { setMessage('Chọn lô còn hàng và nhập số lượng dương không vượt tồn.'); return }
      if (seen.has(row.lotProductId)) { setMessage('Mỗi nguyên liệu trong lô chỉ xuất hiện một lần.'); return }
      seen.add(row.lotProductId)
    }
    setMessage('')
    try { const result = await create.mutateAsync({ issueNo: number.trim(), recipient: recipient.trim() || null, issueDate: date, createdByUserId: session.data.id, lines: rows.map((row) => ({ lotProductId: row.lotProductId, quantity: Number(row.quantity) })) }); onCreated(result.id); toast('Đã tạo phiếu xuất nháp.', 'success') } catch { /* Hiển thị lỗi trong biểu mẫu. */ }
  }
  return <Modal open title="Tạo phiếu xuất" onClose={onClose}><form onSubmit={(event) => void submit(event)} className="mt-5 grid gap-4"><label className="grid gap-2 text-sm text-[#343544]">Mã phiếu<LibInput required maxLength={50} value={number} onChange={(event) => setNumber(event.target.value)} placeholder="Ví dụ: PX001"/></label><label className="grid gap-2 text-sm text-[#343544]">Người nhận<LibInput maxLength={200} value={recipient} onChange={(event) => setRecipient(event.target.value)} placeholder="Không bắt buộc"/></label><label className="grid gap-2 text-sm text-[#343544]">Ngày xuất<LibInput type="date" required value={date} onChange={(event) => setDate(event.target.value)} className="min-h-10 rounded-lg border border-[#e9eaf0] bg-[#fafafd] px-3 text-xs"/></label><div className="grid gap-3">{rows.map((row, index) => <div key={row.key} className="grid gap-3 rounded-xl border border-[#eceef2] p-3"><div className="flex justify-between"><LibText className="text-xs font-semibold">Dòng {index + 1}</LibText>{rows.length > 1 && <LibButton onClick={() => setRows((values) => values.filter((value) => value.key !== row.key))} className="text-xs text-[#c45c5c]">Xóa dòng</LibButton>}</div><label className="grid gap-1 text-xs text-[#555765]">Nguyên liệu và lô<LibSelect required value={row.lotProductId} onChange={(event) => change(row.key, { lotProductId: event.target.value })} className="min-h-10 rounded-lg border border-[#e9eaf0] bg-white px-3 text-xs"><option value="">Chọn lô còn hàng</option>{available.map((item) => <option key={item.lotProductId} value={item.lotProductId}>{item.productName} · {item.lotCode} · còn {item.quantity} {item.unit}</option>)}</LibSelect></label><label className="grid gap-1 text-xs text-[#555765]">Số lượng<LibInput required inputMode="decimal" value={row.quantity} onChange={(event) => change(row.key, { quantity: event.target.value })}/></label></div>)}</div><LibButton onClick={() => setRows((values) => [...values, makeRow()])} className="min-h-10 rounded-lg border border-dashed border-[#c9c5ee] text-xs font-semibold text-[#6d67d4]">+ Thêm dòng nguyên liệu</LibButton><LibText as="p" className="text-xs leading-5 text-[#858797]">Phiếu mới ở trạng thái nháp; tồn được trừ khi xác nhận.</LibText>{!session.data && <LibText as="p" className="text-xs text-[#858797]">Đăng nhập để tạo phiếu.</LibText>}{!available.length && <LibText as="p" className="text-xs text-[#858797]">Chưa có lô còn hàng để xuất.</LibText>}{(message || create.error || stock.error) && <LibText as="p" role="alert" className="text-xs text-red-600">{message || create.error?.message || 'Không thể tải tồn kho.'}</LibText>}<LibButton type="submit" disabled={!session.data || !available.length || create.isPending} className="min-h-11 rounded-lg bg-[#6d67d4] text-sm font-semibold text-white disabled:opacity-50">{create.isPending ? 'Đang lưu...' : 'Tạo phiếu nháp'}</LibButton></form></Modal>
}
