import { useState } from 'react'
import { Icon } from '../../../shared/components/Icon/Icon'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibLabel } from '../../../shared/components/LibLabel/LibLabel'
import { LibTable, type LibTableColumn } from '../../../shared/components/LibTable/LibTable'
import { LibText } from '../../../shared/components/LibText/LibText'
import { QueryState } from '../../../shared/components/QueryState/QueryState'
import type { components } from '../../../shared/api/generated/schema'
import { useReceipts } from '../queries/useReceipts'
import { useConfirmBatch } from '../queries/useConfirmBatch'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import { IssuesPanel } from '../components/IssuesPanel'
import { CreateReceiptModal } from '../components/CreateReceiptModal'
import { CreateBatchModal } from '../components/CreateBatchModal'
import { ExcelImportModal } from '../components/ExcelImportModal'

type LotProduct = components['schemas']['LotProductDto']
const columns: LibTableColumn<LotProduct>[] = [
  { key: 'product', title: 'Sản phẩm', render: (item) => <div><LibText as="strong" className="block text-[#343544]">{item.name}</LibText><LibText as="small" className="text-[#999aa8]">{item.sku}</LibText></div> },
  { key: 'quantity', title: 'Số lượng', render: (item) => `${item.receivedQuantity} ${item.unit}` },
  { key: 'expiry', title: 'Hạn sử dụng', render: (item) => item.expiryDate ?? 'Không có' },
]

export function StockDocumentsPage({ openImport = false, initialType = 'receipts', initialId, initialBatchId }: { openImport?: boolean; initialType?: 'receipts' | 'issues'; initialId?: string; initialBatchId?: string }) {
  const [type, setType] = useState<'receipts' | 'issues'>(initialType)
  return <><div className="mx-auto max-w-[1500px] px-4 pt-7 sm:px-8 lg:px-10"><div className="inline-flex rounded-lg border border-[#e9eaf0] bg-white p-1" aria-label="Loại phiếu"><LibButton aria-pressed={type === 'receipts'} onClick={() => setType('receipts')} className={`min-h-9 rounded-md px-4 text-xs font-semibold ${type === 'receipts' ? 'bg-[#efedfd] text-[#625ccb]' : 'text-[#858797]'}`}>Phiếu nhập</LibButton><LibButton aria-pressed={type === 'issues'} onClick={() => setType('issues')} className={`min-h-9 rounded-md px-4 text-xs font-semibold ${type === 'issues' ? 'bg-[#efedfd] text-[#625ccb]' : 'text-[#858797]'}`}>Phiếu xuất</LibButton></div></div>{type === 'receipts' ? <ReceiptDetails openImport={openImport} initialId={initialType === 'receipts' ? initialId : undefined} initialBatchId={initialBatchId}/> : <section className="mx-auto max-w-[1500px] px-4 pb-10 pt-6 sm:px-8 lg:px-10"><div className="mb-6 flex items-start gap-4"><div className="grid size-11 shrink-0 place-items-center rounded-xl bg-[#efedfd] text-[#6d67d4]"><Icon name="file" size={21}/></div><div><LibText as="h1" className="text-2xl font-bold tracking-tight text-[#242535]">Phiếu xuất</LibText><LibText as="p" className="mt-2 text-[13px] text-[#858797]">Theo dõi nguyên liệu xuất từ các lô đã xác nhận.</LibText></div></div><IssuesPanel initialId={initialType === 'issues' ? initialId : undefined}/></section>}</>
}

function ReceiptDetails({ openImport, initialId, initialBatchId }: { openImport: boolean; initialId?: string; initialBatchId?: string }) {
  const receipts = useReceipts()
  const confirmBatch = useConfirmBatch()
  const showToast = useToast()
  const [confirming, setConfirming] = useState(false)
  const [creating, setCreating] = useState(false)
  const [creatingBatch, setCreatingBatch] = useState(false)
  const [importing, setImporting] = useState(openImport)
  const [receiptId, setReceiptId] = useState<string | undefined>(initialId)
  const [batchId, setBatchId] = useState<string | undefined>(initialBatchId)
  const [lotId, setLotId] = useState<string>()
  if (receipts.isPending || receipts.error) return <QueryState loading={receipts.isPending} error={receipts.error} onRetry={() => void receipts.refetch()}/>
  const receipt = receipts.data.find((item) => item.id === receiptId) ?? receipts.data[0]
  const batch = receipt?.batches.find((item) => item.id === batchId) ?? receipt?.batches[0]
  const lot = batch?.lots.find((item) => item.id === lotId) ?? batch?.lots[0]
  return <section className="mx-auto max-w-[1500px] px-4 pb-10 pt-8 sm:px-8 lg:px-10">
    <div className="mb-8 flex flex-wrap items-start gap-4"><div className="grid size-11 shrink-0 place-items-center rounded-xl bg-[#efedfd] text-[#6d67d4]"><Icon name="file" size={21}/></div><div><LibText as="h1" className="text-2xl font-bold tracking-tight text-[#242535]">Phiếu nhập</LibText><LibText as="p" className="mt-2 text-[13px] text-[#858797]">Theo dõi từng đợt nhận hàng, lô và sản phẩm trong kho.</LibText></div><LibButton onClick={() => setCreating(true)} className="ml-auto min-h-10 rounded-lg bg-[#6d67d4] px-4 text-sm font-semibold text-white">+ Tạo phiếu</LibButton></div>
    <div className="rounded-xl border border-[#eceef2] bg-white p-4 sm:p-6">
      {receipts.data.length === 0 ? <LibText as="p" className="py-8 text-center text-sm text-[#858797]">Chưa có phiếu nhập.</LibText> : <>
        <div className="mb-6"><LibText as="p" className="mb-2 text-[11px] font-semibold uppercase tracking-[0.09em] text-[#898b9c]">Chọn phiếu nhập</LibText><div className="flex flex-wrap gap-2" aria-label="Chọn phiếu nhập">{receipts.data.map((item) => <LibButton key={item.id} aria-pressed={receipt?.id === item.id} onClick={() => { setReceiptId(item.id); setBatchId(undefined); setLotId(undefined) }} className={`min-h-10 rounded-lg border px-3 py-2 text-xs ${receipt?.id === item.id ? 'border-[#a5a0e8] bg-[#f1f0fd] font-semibold text-[#625ccb]' : 'border-[#e9eaf0] text-[#666877]'}`}>{item.receiptNo}</LibButton>)}</div></div>
        {receipt && <>
          <div className="flex items-start gap-3 border-b border-[#f0f0f4] pb-5"><div className="grid size-9 shrink-0 place-items-center rounded-lg bg-[#efedfd] text-[#6d67d4]"><Icon name="file" size={17}/></div><div><LibText as="p" className="text-[11px] font-semibold uppercase tracking-[0.09em] text-[#8b8d9e]">Phiếu nhập</LibText><LibText as="h2" className="mt-1 text-base font-semibold text-[#242535]">{receipt.receiptNo}</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">Nhà cung cấp: {receipt.supplierName || 'Chưa có'} · {receipt.batches.length} đợt nhập</LibText></div></div>
          <div className="mt-5 rounded-xl border border-[#e7e5f6] bg-[#f9f9fe] p-4 sm:ml-4 sm:p-5">
            <div className="flex flex-wrap items-start gap-3"><LibText className="grid size-7 shrink-0 place-items-center rounded-full bg-[#e9e7fb] text-xs font-semibold text-[#6d67d4]">1</LibText><div><LibText as="h3" className="text-sm font-semibold text-[#343544]">Đợt nhập</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">Các lần nhận hàng thuộc phiếu này</LibText></div>{receipt.status === 'Open' && <div className="ml-auto flex flex-wrap gap-2"><LibButton onClick={() => setImporting(true)} className="min-h-9 rounded-lg border border-[#dedaf8] bg-white px-3 text-xs font-semibold text-[#625ccb]">Nhập Excel</LibButton><LibButton onClick={() => setCreatingBatch(true)} className="min-h-9 rounded-lg border border-[#dedaf8] bg-white px-3 text-xs font-semibold text-[#625ccb]">+ Thêm đợt</LibButton></div>}</div>
            <div className="mt-4 flex flex-wrap gap-2">{receipt.batches.map((item) => <LibButton key={item.id} aria-pressed={batch?.id === item.id} onClick={() => { setBatchId(item.id); setLotId(undefined) }} className={`min-h-10 rounded-lg border px-3 py-2 text-xs ${batch?.id === item.id ? 'border-[#a5a0e8] bg-white font-semibold text-[#625ccb] shadow-sm' : 'border-[#e4e5ed] bg-white text-[#666877]'}`}>Đợt {item.batchNo} · {item.receivedDate}</LibButton>)}</div>
            {!batch ? <LibText as="p" className="mt-4 text-xs text-[#858797]">Chưa có đợt nhập.</LibText> : <>
              <div className="mt-4 flex flex-wrap items-center gap-2"><LibText className="text-xs text-[#858797]">Trạng thái đợt {batch.batchNo}:</LibText><LibLabel type={batch.status === 'Confirmed' ? 'completed' : 'neutral'}>{batch.status === 'Confirmed' ? 'Đã xác nhận' : batch.status === 'Cancelled' ? 'Đã hủy' : 'Bản nháp'}</LibLabel><LibText className="text-xs text-[#999aa8]">{batch.status === 'Confirmed' ? 'Đã tính vào tồn kho' : 'Chưa tính vào tồn kho'}</LibText>{batch.status === 'Draft' && <LibButton onClick={() => { confirmBatch.reset(); setConfirming(true) }} className="min-h-10 rounded-lg bg-[#7068d8] px-3 py-2 text-xs font-semibold text-white sm:ml-auto">Xác nhận đợt nhập</LibButton>}</div>
              <div className="mt-5 rounded-xl border border-[#e8e9f0] bg-white p-4 sm:ml-4 sm:p-5">
                <div className="flex items-start gap-3"><LibText className="grid size-7 shrink-0 place-items-center rounded-full bg-[#f1f0fd] text-xs font-semibold text-[#6d67d4]">2</LibText><div><LibText as="h3" className="text-sm font-semibold text-[#343544]">Lô hàng trong đợt {batch.batchNo}</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">Chọn lô để xem sản phẩm bên trong</LibText></div></div>
                <div className="mt-4 flex flex-wrap gap-2">{batch.lots.map((item) => <LibButton key={item.id} aria-pressed={lot?.id === item.id} onClick={() => setLotId(item.id)} className={`min-h-10 rounded-lg border px-3 py-2 text-xs ${lot?.id === item.id ? 'border-[#a5a0e8] bg-[#f4f3fe] font-semibold text-[#625ccb]' : 'border-[#e9eaf0] text-[#666877]'}`}>{item.lotCode} · {item.products.length} sản phẩm</LibButton>)}</div>
                {!lot ? <LibText as="p" className="mt-4 text-xs text-[#858797]">Chưa có lô hàng.</LibText> : <div className="mt-5 border-l-2 border-[#e6e4f8] pl-3 sm:ml-4 sm:pl-4"><div className="flex items-start gap-3"><LibText className="grid size-7 shrink-0 place-items-center rounded-full bg-[#f5f5fa] text-xs font-semibold text-[#77798b]">3</LibText><div><LibText as="h3" className="text-sm font-semibold text-[#343544]">Sản phẩm trong lô {lot.lotCode}</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">{lot.products.length} sản phẩm trong lô này</LibText></div></div>
                  <div className="mt-4 grid gap-2 lg:hidden">{lot.products.map((item) => <div key={item.id} className="rounded-lg border border-[#eceef2] bg-[#fcfcfe] p-3"><LibText as="strong" className="block text-sm text-[#343544]">{item.name}</LibText><LibText as="p" className="mt-1 text-xs text-[#999aa8]">{item.sku}</LibText><div className="mt-3 flex flex-wrap justify-between gap-3 border-t border-[#eff0f4] pt-3 text-xs"><LibText className="text-[#858797]">Số lượng: <LibText className="font-semibold text-[#343544]">{item.receivedQuantity} {item.unit}</LibText></LibText><LibText className="text-[#858797]">Hạn sử dụng: <LibText className="text-[#343544]">{item.expiryDate ?? 'Không có'}</LibText></LibText></div></div>)}</div>
                  <div className="mt-4 hidden overflow-hidden rounded-lg border border-[#eceef2] lg:block"><LibTable ariaLabel={`Sản phẩm trong lô ${lot.lotCode}`} columns={columns} rows={lot.products} getRowKey={(item) => item.id}/></div>
                </div>}
              </div>
            </>}
          </div>
        </>}
      </>}
    </div>
    <Modal open={confirming} title="Xác nhận đợt nhập" onClose={() => setConfirming(false)}>
      <LibText as="p" className="mt-4 text-sm leading-6 text-[#666877]">Xác nhận đợt {batch?.batchNo} của phiếu {receipt?.receiptNo}? Số lượng trong đợt sẽ được cộng vào tồn kho.</LibText>
      {confirmBatch.error && <LibText as="p" role="alert" className="mt-3 text-sm text-red-600">{confirmBatch.error.message}</LibText>}
      <div className="mt-5 flex justify-end gap-2"><LibButton onClick={() => setConfirming(false)} className="rounded-lg border border-[#e9eaf0] px-4 py-2 text-sm">Hủy</LibButton><LibButton disabled={confirmBatch.isPending} onClick={async () => { if (!receipt || !batch) return; try { await confirmBatch.mutateAsync({ receiptId: receipt.id, batchId: batch.id }); setConfirming(false); showToast('Đã xác nhận đợt nhập.', 'success') } catch { /* Hiển thị lỗi trong hộp thoại. */ } }} className="rounded-lg bg-[#7068d8] px-4 py-2 text-sm font-semibold text-white disabled:opacity-50">{confirmBatch.isPending ? 'Đang xử lý...' : 'Xác nhận'}</LibButton></div>
    </Modal>
    {creating && <CreateReceiptModal onClose={() => setCreating(false)} onCreated={(id) => { setReceiptId(id); setBatchId(undefined); setLotId(undefined); setCreating(false) }}/>} 
    {creatingBatch && receipt && <CreateBatchModal receiptId={receipt.id} nextNumber={Math.max(0, ...receipt.batches.map((item) => Number(item.batchNo))) + 1} onClose={() => setCreatingBatch(false)} onCreated={(id) => { setBatchId(id); setLotId(undefined); setCreatingBatch(false) }}/>} 
    {importing && receipt && <ExcelImportModal receiptId={receipt.id} receiptNo={receipt.receiptNo} nextNumber={Math.max(0, ...receipt.batches.map((item) => Number(item.batchNo))) + 1} onClose={() => setImporting(false)} onCreated={(id) => { setBatchId(id); setLotId(undefined); setImporting(false) }}/>} 
  </section>
}
