import { useState, type FormEvent } from 'react'
import { LibButton } from '../LibButton/LibButton'
import { LibInput } from '../LibInput/LibInput'
import { LibText } from '../LibText/LibText'
import { Modal } from '../Modal/Modal'

export type DateRange = { from: string; to: string }
export function LibDateRangeModal({ value, onApply, onClose }: { value: DateRange; onApply: (value: DateRange) => void; onClose: () => void }) {
  const [from, setFrom] = useState(value.from)
  const [to, setTo] = useState(value.to)
  const invalid = Boolean(from && to && from > to)
  const submit = (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); if (!invalid) { onApply({ from, to }); onClose() } }
  return <Modal open title="Chọn khoảng thời gian" onClose={onClose}><form onSubmit={submit} className="mt-5 grid gap-4"><LibText as="p" className="text-xs leading-5 text-[#858797]">Để trống một đầu nếu không muốn giới hạn ngày. Ngày bắt đầu và kết thúc đều được tính.</LibText><label className="grid gap-2 text-sm text-[#343544]">Từ ngày<LibInput type="date" value={from} onChange={(event) => setFrom(event.target.value)}/></label><label className="grid gap-2 text-sm text-[#343544]">Đến ngày<LibInput type="date" value={to} onChange={(event) => setTo(event.target.value)}/></label>{invalid && <LibText as="p" role="alert" className="text-xs text-red-600">Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.</LibText>}<div className="flex flex-wrap justify-end gap-2"><LibButton onClick={() => { setFrom(''); setTo('') }} className="rounded-lg px-4 py-2 text-sm text-[#77798b]">Xóa khoảng ngày</LibButton><LibButton type="submit" disabled={invalid} className="rounded-lg bg-[#6d67d4] px-4 py-2 text-sm font-semibold text-white disabled:opacity-50">Áp dụng</LibButton></div></form></Modal>
}
