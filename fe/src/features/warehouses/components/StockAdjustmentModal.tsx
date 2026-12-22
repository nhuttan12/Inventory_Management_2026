import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import type { components } from '../../../shared/api/generated/schema'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibSelect } from '../../../shared/components/LibSelect/LibSelect'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'

type Stock = components['schemas']['StockDto']
export function StockAdjustmentModal({ lots, onClose }: { lots: Stock[]; onClose: () => void }) {
  const [lotId, setLotId] = useState('')
  const [expected, setExpected] = useState<number>()
  const [counted, setCounted] = useState('')
  const [reason, setReason] = useState('')
  const client = useQueryClient(); const toast = useToast()
  const lot = lots.find((item) => item.lotProductId === lotId)
  const save = useMutation({ mutationFn: async () => {
    const { error, response } = await api.POST('/api/inventory/adjustments', { headers: { 'X-Requested-With': 'XMLHttpRequest' }, body: { lotProductId: lotId, expectedQuantity: expected!, countedQuantity: Number(counted), reason: reason.trim() } })
    if (response.status === 409) { await client.invalidateQueries({ queryKey: ['inventory', 'stock'] }); throw new Error('Tồn kho đã thay đổi hoặc số lượng không thay đổi. Hãy chọn lại lô và kiểm tra.') }
    if (!response.ok) throw apiError(error)
  }, onSuccess: async () => { await Promise.all([client.invalidateQueries({ queryKey: ['inventory'] }), client.invalidateQueries({ queryKey: ['stock', 'history'] })]); toast('Đã ghi nhận kiểm kê.', 'success'); onClose() } })
  const submit = (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); if (lot && expected !== undefined && counted.trim() && Number(counted) >= 0 && reason.trim()) save.mutate() }
  return <Modal open title="Kiểm kê và điều chỉnh" onClose={onClose}><form onSubmit={submit} className="mt-5 grid gap-4"><label className="grid gap-2 text-sm">Lô nguyên liệu<LibSelect required value={lotId} onChange={(event) => { const next = lots.find((item) => item.lotProductId === event.target.value); setLotId(event.target.value); setExpected(next ? Number(next.quantity) : undefined); setCounted(''); save.reset() }}><option value="">Chọn lô</option>{lots.map((item) => <option key={item.lotProductId} value={item.lotProductId}>{item.productName} · {item.lotCode} · {item.quantity} {item.unit}</option>)}</LibSelect></label>{lot && <LibText as="p" className="text-xs text-[#858797]">Tồn khi bắt đầu kiểm kê: {expected} {lot.unit}. Số lượng chênh lệch sẽ được ghi vào lịch sử.</LibText>}<label className="grid gap-2 text-sm">Số lượng thực tế<LibInput type="number" min="0" step="0.001" required value={counted} onChange={(event) => setCounted(event.target.value)}/></label><label className="grid gap-2 text-sm">Lý do điều chỉnh hoặc hao hụt<LibInput required maxLength={500} value={reason} onChange={(event) => setReason(event.target.value)}/></label>{save.error && <LibText as="p" role="alert" className="text-xs text-red-600">{save.error.message}</LibText>}<LibButton type="submit" disabled={save.isPending || !lot} className="min-h-11 rounded-lg bg-[#6d67d4] text-sm font-semibold text-white disabled:opacity-50">{save.isPending ? 'Đang lưu...' : 'Xác nhận kiểm kê'}</LibButton></form></Modal>
}
