import { LibSelect } from '../../../shared/components/LibSelect/LibSelect'
import { useState, type FormEvent } from 'react'
import { useSession } from '../../auth/queries/useSession'
import { useProducts } from '../../products/queries/useProducts'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import { useCreateBatch } from '../queries/useCreateBatch'
import type { components } from '../../../shared/api/generated/schema'

type Row = { key: string; lotCode: string; productId: string; quantity: string; expiryDate: string }
const makeRow = (): Row => ({ key: crypto.randomUUID(), lotCode: '', productId: '', quantity: '', expiryDate: '' })
const localDate = () => { const date = new Date(); return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}` }

export function CreateBatchModal({ receiptId, nextNumber, onClose, onCreated }: { receiptId: string; nextNumber: number; onClose: () => void; onCreated: (id: string) => void }) {
  const products = useProducts()
  const session = useSession()
  const create = useCreateBatch()
  const toast = useToast()
  const [batchNo, setBatchNo] = useState(String(nextNumber))
  const [date, setDate] = useState(localDate)
  const [rows, setRows] = useState<Row[]>(() => [makeRow()])
  const [message, setMessage] = useState('')
  const active = (products.data ?? []).filter((product) => product.isActive)
  const change = (key: string, patch: Partial<Row>) => setRows((values) => values.map((value) => value.key === key ? { ...value, ...patch } : value))
  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const number = Number(batchNo)
    if (!session.data || !Number.isSafeInteger(number) || number < 1 || !date) { setMessage('Vui lòng kiểm tra số đợt, ngày nhận và tài khoản.'); return }
    const lots = new Map<string, components['schemas']['ReceiptLotInput']>()
    const pairs = new Set<string>()
    for (const row of rows) {
      const lotCode = row.lotCode.trim(); const product = active.find((value) => value.id === row.productId); const quantity = Number(row.quantity)
      const pair = `${lotCode.toLocaleLowerCase('vi')}:${row.productId}`
      if (!lotCode || !product || !/^\d+(\.\d{1,3})?$/.test(row.quantity.trim()) || !Number.isFinite(quantity) || quantity <= 0) { setMessage('Mỗi dòng cần mã lô, nguyên liệu và số lượng dương (tối đa 3 chữ số thập phân).'); return }
      if (pairs.has(pair)) { setMessage('Một nguyên liệu chỉ được xuất hiện một lần trong cùng lô.'); return }
      pairs.add(pair)
      const lotKey = lotCode.toLocaleLowerCase('vi')
      const lot = lots.get(lotKey) ?? { lotCode, products: [] }
      lot.products.push({ productId: product.id, quantity, unit: product.unit, manufacturedDate: null, expiryDate: row.expiryDate || null })
      lots.set(lotKey, lot)
    }
    setMessage('')
    try { const result = await create.mutateAsync({ receiptId, body: { batchNo: number, receivedDate: date, createdByUserId: session.data.id, lots: [...lots.values()] } }); onCreated(result.id); toast('Đã tạo đợt nhập nháp.', 'success') } catch { /* Hiển thị lỗi trong biểu mẫu. */ }
  }
  return <Modal open title="Thêm đợt nhập" onClose={onClose}><form onSubmit={(event) => void submit(event)} className="mt-5 grid gap-4"><div className="grid grid-cols-2 gap-3"><label className="grid gap-2 text-xs text-[#555765]">Số đợt<LibInput required inputMode="numeric" value={batchNo} onChange={(event) => setBatchNo(event.target.value)}/></label><label className="grid gap-2 text-xs text-[#555765]">Ngày nhận<LibInput type="date" required value={date} onChange={(event) => setDate(event.target.value)} className="min-h-10 min-w-0 rounded-lg border border-[#e9eaf0] bg-[#fafafd] px-2 text-xs"/></label></div><LibText as="p" className="text-xs leading-5 text-[#858797]">Các dòng có cùng mã lô sẽ được nhóm vào một lô. Đợt mới ở trạng thái nháp.</LibText><div className="grid gap-3">{rows.map((row, index) => <div key={row.key} className="grid gap-3 rounded-xl border border-[#eceef2] p-3"><div className="flex justify-between"><LibText className="text-xs font-semibold">Dòng {index + 1}</LibText>{rows.length > 1 && <LibButton onClick={() => setRows((values) => values.filter((value) => value.key !== row.key))} className="text-xs text-[#c45c5c]">Xóa dòng</LibButton>}</div><label className="grid gap-1 text-xs text-[#555765]">Mã lô<LibInput required maxLength={100} value={row.lotCode} onChange={(event) => change(row.key, { lotCode: event.target.value })}/></label><label className="grid gap-1 text-xs text-[#555765]">Nguyên liệu<LibSelect required value={row.productId} onChange={(event) => change(row.key, { productId: event.target.value })} className="min-h-10 rounded-lg border border-[#e9eaf0] bg-white px-3 text-xs"><option value="">Chọn nguyên liệu</option>{active.map((product) => <option key={product.id} value={product.id}>{product.name} · {product.sku} ({product.unit})</option>)}</LibSelect></label><div className="grid grid-cols-2 gap-3"><label className="grid gap-1 text-xs text-[#555765]">Số lượng<LibInput required inputMode="decimal" value={row.quantity} onChange={(event) => change(row.key, { quantity: event.target.value })}/></label><label className="grid gap-1 text-xs text-[#555765]">Hạn sử dụng<LibInput type="date" value={row.expiryDate} onChange={(event) => change(row.key, { expiryDate: event.target.value })} className="min-h-10 min-w-0 rounded-lg border border-[#e9eaf0] bg-[#fafafd] px-2 text-xs"/></label></div></div>)}</div><LibButton onClick={() => setRows((values) => [...values, makeRow()])} className="min-h-10 rounded-lg border border-dashed border-[#c9c5ee] text-xs font-semibold text-[#6d67d4]">+ Thêm dòng nguyên liệu</LibButton>{products.error && <LibText as="p" role="alert" className="text-xs text-red-600">Không thể tải nguyên liệu.</LibText>}{!session.data && <LibText as="p" className="text-xs text-[#858797]">Đăng nhập để tạo đợt nhập.</LibText>}{(message || create.error) && <LibText as="p" role="alert" className="text-xs text-red-600">{message || create.error?.message}</LibText>}<LibButton type="submit" disabled={!session.data || !active.length || create.isPending} className="min-h-11 rounded-lg bg-[#6d67d4] text-sm font-semibold text-white disabled:opacity-50">{create.isPending ? 'Đang lưu...' : 'Tạo đợt nháp'}</LibButton></form></Modal>
}
