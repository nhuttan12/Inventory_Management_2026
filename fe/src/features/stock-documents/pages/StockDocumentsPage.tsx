import { useState } from 'react'
import { Icon } from '../../../shared/components/Icon/Icon'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibLabel } from '../../../shared/components/LibLabel/LibLabel'
import { LibTable, type LibTableColumn } from '../../../shared/components/LibTable/LibTable'
import { LibText } from '../../../shared/components/LibText/LibText'
import { sampleReceipts, type SampleLotProduct } from '../data/receiptSamples'

const columns: LibTableColumn<SampleLotProduct>[] = [
  { key: 'product', title: 'Sản phẩm', render: (item) => <div><LibText as="strong" className="block text-[#343544]">{item.name}</LibText><LibText as="small" className="text-[#999aa8]">{item.sku}</LibText></div> },
  { key: 'quantity', title: 'Số lượng', render: (item) => `${item.quantity} ${item.unit}` },
  { key: 'expiry', title: 'Hạn sử dụng', render: (item) => item.expiry ?? 'Không có' },
]

export function StockDocumentsPage() {
  const receipt = sampleReceipts[0]
  const [batchIndex, setBatchIndex] = useState(0)
  const [lotIndex, setLotIndex] = useState(0)
  const batch = receipt.batches[batchIndex]
  const lot = batch.lots[lotIndex]
  return <section className="mx-auto max-w-[1500px] px-4 pb-10 pt-8 sm:px-8 lg:px-10">
    <div className="mb-8 flex items-start gap-4"><div className="grid size-11 shrink-0 place-items-center rounded-xl bg-[#efedfd] text-[#6d67d4]"><Icon name="file" size={21}/></div><div><LibText as="h1" className="text-2xl font-bold tracking-tight text-[#242535]">Phiếu nhập</LibText><LibText as="p" className="mt-2 text-[13px] leading-relaxed text-[#858797]">Theo dõi từng đợt nhận hàng, lô và sản phẩm trong kho.</LibText></div></div>
    <div className="rounded-xl border border-[#eceef2] bg-white p-5 shadow-[0_2px_6px_rgba(25,27,54,0.015)]">
      <div className="flex flex-wrap items-start justify-between gap-3 border-b border-[#f0f0f4] pb-5"><div><LibText as="h2" className="text-base font-semibold text-[#343544]">{receipt.id}</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">Nhà cung cấp: {receipt.supplier} · {receipt.batches.length} đợt nhập</LibText></div></div>
      <div className="mt-5"><LibText as="h3" className="text-sm font-semibold text-[#343544]">Đợt nhập</LibText><div className="mt-3 flex flex-wrap gap-2" aria-label="Chọn đợt nhập">{receipt.batches.map((item, index) => <LibButton key={item.id} aria-pressed={batchIndex === index} onClick={() => { setBatchIndex(index); setLotIndex(0) }} className={`rounded-lg border px-3 py-2 text-left text-xs ${batchIndex === index ? 'border-[#a5a0e8] bg-[#f1f0fd] text-[#625ccb]' : 'border-[#e9eaf0] text-[#666877] hover:bg-[#f8f8fc]'}`}>{item.id} · {item.date}</LibButton>)}</div></div>
      <div className="mt-5 flex flex-wrap items-center gap-2"><LibText className="text-xs text-[#858797]">Trạng thái {batch.id.toLowerCase()}:</LibText><LibLabel type={batch.status === 'Confirmed' ? 'completed' : 'neutral'}>{batch.status === 'Confirmed' ? 'Đã xác nhận' : 'Bản nháp'}</LibLabel><LibText className="text-xs text-[#999aa8]">{batch.status === 'Confirmed' ? 'Đã tính vào tồn kho' : 'Chưa tính vào tồn kho'}</LibText></div>
      <div className="mt-5"><LibText as="h3" className="text-sm font-semibold text-[#343544]">Lô hàng trong {batch.id.toLowerCase()}</LibText><div className="mt-3 flex flex-wrap gap-2" aria-label="Chọn lô hàng">{batch.lots.map((item, index) => <LibButton key={item.code} aria-pressed={lotIndex === index} onClick={() => setLotIndex(index)} className={`rounded-lg border px-3 py-2 text-xs ${lotIndex === index ? 'border-[#a5a0e8] bg-[#f1f0fd] text-[#625ccb]' : 'border-[#e9eaf0] text-[#666877] hover:bg-[#f8f8fc]'}`}>{item.code} · {item.products.length} sản phẩm</LibButton>)}</div></div>
      <div className="mt-6 overflow-hidden rounded-lg border border-[#eceef2]"><div className="px-5 py-4"><LibText as="h3" className="text-sm font-semibold text-[#343544]">Sản phẩm trong lô {lot.code}</LibText></div><LibTable ariaLabel={`Sản phẩm trong lô ${lot.code}`} columns={columns} rows={lot.products} getRowKey={(item) => item.sku}/></div>
    </div>
  </section>
}
