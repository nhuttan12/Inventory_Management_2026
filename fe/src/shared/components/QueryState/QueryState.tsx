import { LibButton } from '../LibButton/LibButton'
import { LibText } from '../LibText/LibText'

export function QueryState({ loading, error, onRetry }: { loading: boolean; error: Error | null; onRetry: () => void }) {
  if (loading) return <LibText as="p" role="status" className="p-6 text-sm text-[#858797]">Đang tải dữ liệu...</LibText>
  if (!error) return null
  return <div role="alert" className="m-4 rounded-lg border border-red-100 bg-red-50 p-4 text-sm text-red-700"><LibText as="p">{error.message}</LibText><LibButton className="mt-3 rounded-md bg-white px-3 py-2 text-xs font-semibold" onClick={onRetry}>Thử lại</LibButton></div>
}
