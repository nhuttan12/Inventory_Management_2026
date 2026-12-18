export type SampleLotProduct = { sku: string; name: string; quantity: number; unit: string; expiry: string | null }
export type SampleLot = { code: string; products: SampleLotProduct[] }
export type SampleBatch = { id: string; date: string; status: 'Confirmed' | 'Draft'; lots: SampleLot[] }
export type SampleReceipt = { id: string; supplier: string; batches: SampleBatch[] }

// Dữ liệu giao diện, không đại diện cho tồn kho thực tế.
export const sampleReceipts: SampleReceipt[] = [
  { id: 'PN-2026-089', supplier: 'An Phát', batches: [
    { id: 'Đợt 1', date: '17/12/2026', status: 'Confirmed', lots: [
      { code: 'LO-A01', products: [{ sku: 'SP001', name: 'Bàn phím không dây', quantity: 20, unit: 'Cái', expiry: null }, { sku: 'SP002', name: 'Chuột không dây', quantity: 30, unit: 'Cái', expiry: null }] },
      { code: 'LO-A02', products: [{ sku: 'SP003', name: 'Thùng carton', quantity: 50, unit: 'Thùng', expiry: null }] },
    ] },
    { id: 'Đợt 2', date: '18/12/2026', status: 'Draft', lots: [
      { code: 'LO-B01', products: [{ sku: 'SP001', name: 'Bàn phím không dây', quantity: 10, unit: 'Cái', expiry: null }] },
    ] },
  ] },
]
