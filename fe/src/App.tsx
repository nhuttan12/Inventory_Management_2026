import { LibInput } from './shared/components/LibInput/LibInput'
import { Icon, type IconName } from './shared/components/Icon/Icon'
import { Header, type SearchTarget } from './app/components/Header/Header'
import { LibText } from './shared/components/LibText/LibText'
import { LibButton } from './shared/components/LibButton/LibButton'
import { LibLabel, type LibLabelType } from './shared/components/LibLabel/LibLabel'
import { useState, type FormEvent } from 'react'
import './App.css'
import { useSendChatMessage } from './features/ai-chat/queries/useSendChatMessage'
import { AssistantMessageContent } from './features/ai-chat/components/AssistantMessageContent'
import type { ChatMessage } from './features/ai-chat/api/chatApi'
import { useToast } from './shared/components/Toast/ToastContext'
import { ProductsPage } from './features/products/pages/ProductsPage'
import { WarehousesPage } from './features/warehouses/pages/WarehousesPage'
import { StockDocumentsPage } from './features/stock-documents/pages/StockDocumentsPage'
import { useProducts } from './features/products/queries/useProducts'
import { useStock } from './features/warehouses/queries/useStock'
import { useReceipts } from './features/stock-documents/queries/useReceipts'
import { QueryState } from './shared/components/QueryState/QueryState'
import { MenuPage } from './features/menu/pages/MenuPage'
import { SalesPage } from './features/sales/pages/SalesPage'
import { StaffPage } from './features/staff/pages/StaffPage'
import { ReportsPage } from './features/reports/pages/ReportsPage'
import { useSession } from './features/auth/queries/useSession'
import { SettingsPage } from './features/settings/pages/SettingsPage'
import { useShopSettings } from './features/settings/queries/useShopSettings'
import { LoginPage } from './features/auth/pages/LoginPage'

const nav: { label: string; icon: IconName }[] = [{ label: 'Tổng quan', icon: 'grid' }, { label: 'Bán hàng', icon: 'receipt' }, { label: 'Thực đơn', icon: 'coffee' }, { label: 'Nguyên liệu', icon: 'box' }, { label: 'Kho hàng', icon: 'warehouse' }, { label: 'Phiếu kho', icon: 'file' }, { label: 'Nhân viên', icon: 'users' }, { label: 'Báo cáo', icon: 'chart' }, { label: 'Trợ lý AI', icon: 'sparkle' }]
const prompts: { title: string; description: string; icon: IconName; text: string }[] = [
  { title: 'Tra cứu tồn kho', description: 'Kiểm tra số lượng sản phẩm', icon: 'search', text: 'Kiểm tra tồn kho sản phẩm SP001' },
  { title: 'Tạo phiếu nhập', description: 'Nhập hàng bằng hội thoại', icon: 'plus', text: 'Tôi muốn tạo phiếu nhập kho' },
  { title: 'Nhập từ Excel', description: 'Tải mẫu và nhập hàng loạt', icon: 'file', text: 'Tôi muốn tải mẫu Excel nhập kho' },
  { title: 'Tìm phiếu kho', description: 'Xem lại lịch sử giao dịch', icon: 'clock', text: 'Cho tôi xem các phiếu nhập gần đây' },
]
function App() {
  const session = useSession()
  if (session.isPending || session.isError) return <main className="flex min-h-dvh items-center justify-center bg-[#f8f9fc] px-4"><QueryState loading={session.isPending} error={session.error} onRetry={() => void session.refetch()}/></main>
  if (!session.data) return <LoginPage/>
  return <Workspace key={session.data.id}/>
}

function Workspace() {
  const [input, setInput] = useState('')
  const [messages, setMessages] = useState<ChatMessage[]>([])
  const chat = useSendChatMessage()
  const productsQuery = useProducts()
  const stockQuery = useStock()
  const receiptsQuery = useReceipts()
  const session = useSession()
  const shop = useShopSettings(!!session.data)
  const totalByProduct = new Map<string, number>()
  for (const item of stockQuery.data ?? []) totalByProduct.set(item.productId, (totalByProduct.get(item.productId) ?? 0) + Number(item.quantity))
  const lowStock = productsQuery.data && stockQuery.data ? productsQuery.data.filter((product) => product.isActive && (totalByProduct.get(product.id) ?? 0) < Number(product.minStock)).length : undefined
  const recent: { code: string; type: string; name: string; date: string; status: string; statusType: LibLabelType; down: boolean }[] = (receiptsQuery.data ?? []).slice(0, 3).map((item) => ({ code: item.receiptNo, type: 'Nhập kho', name: item.supplierName || 'Chưa có nhà cung cấp', date: item.receiptDate, status: item.status === 'Closed' ? 'Đã đóng' : item.status === 'Open' ? 'Đang mở' : item.status === 'Cancelled' ? 'Đã hủy' : 'Bản nháp', statusType: item.status === 'Closed' ? 'completed' : item.status === 'Open' ? 'inProgress' : 'neutral', down: true }))
  const [menuOpen, setMenuOpen] = useState(() => window.matchMedia('(min-width: 701px)').matches)
  const [page, setPage] = useState('Tổng quan')
  const [target, setTarget] = useState<(SearchTarget & { nonce: number }) | null>(null)
  const [openExcelImport, setOpenExcelImport] = useState(false)
  const showToast = useToast()
  const setNotice = (message: string) => { if (message) showToast(message) }
  const submit = (event: FormEvent) => {
    event.preventDefault()
    if (!input.trim() || chat.isPending) return
    const next: ChatMessage[] = [...messages, { role: 'user', content: input.trim() }]
    setInput('')
    setMessages(next)
    chat.mutate(next.slice(-19), {
      onSuccess: (reply) => setMessages([...next, reply]),
      onError: (error) => { setMessages(messages); setInput(next[next.length - 1].content); setNotice(error.message) },
    })
  }
  const chooseNav = (label: string) => {
    setTarget(null)
    setOpenExcelImport(false)
    if (window.matchMedia('(max-width: 700px)').matches) setMenuOpen(false)
    if (label === 'Trợ lý AI') {
      setPage('Tổng quan')
      window.setTimeout(() => document.getElementById('assistant')?.scrollIntoView({ behavior: 'smooth' }), 0)
      return
    }
    setPage(label)
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }
  const navigateToResult = (value: SearchTarget) => {
    const pages: Record<string, string> = { product: 'Nguyên liệu', menu: 'Thực đơn', receipt: 'Phiếu kho', issue: 'Phiếu kho', sale: 'Bán hàng' }
    const destination = pages[value.kind]
    if (!destination) return
    chooseNav(destination)
    setTarget({ ...value, nonce: Date.now() })
  }
  return <div className={`app-shell ${menuOpen ? 'menu-is-open' : 'menu-is-closed'}`}>
    {menuOpen && <LibButton className="sidebar-backdrop" onClick={() => setMenuOpen(false)} aria-label="Đóng menu" tabIndex={-1}/>}
    <aside id="main-sidebar" className={`sidebar overflow-y-auto ${menuOpen ? 'sidebar-open' : ''}`} inert={!menuOpen}>
      <div className="sidebar-brand-row">
        <div className="brand"><LibText className="brand-mark"><Icon name="box" size={21}/></LibText><LibText>stock<LibText className="brand-light">wise</LibText><LibText as="small">WAREHOUSE WORKSPACE</LibText></LibText></div>
        <LibButton className="sidebar-close" aria-label="Đóng menu" onClick={() => setMenuOpen(false)}><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"/></svg></LibButton>
      </div>
      <div className="nav-label">KHÔNG GIAN LÀM VIỆC</div><nav className="nav">{nav.map((item) => <LibButton key={item.label} className={item.label === page ? 'nav-item active' : 'nav-item'} aria-current={item.label === page ? 'page' : undefined} onClick={() => chooseNav(item.label)}><Icon name={item.icon}/><LibText>{item.label}</LibText>{item.label === 'Trợ lý AI' && <LibText className="nav-new">MỚI</LibText>}</LibButton>)}</nav>
      <div className="sidebar-bottom shrink-0"><LibButton className={page === 'Cài đặt' ? 'nav-item active' : 'nav-item'} onClick={() => chooseNav('Cài đặt')}><Icon name="settings"/><LibText>Cài đặt</LibText></LibButton><div className="profile"><div className="avatar">{session.data?.displayName?.slice(0, 1).toLocaleUpperCase('vi') ?? '•'}</div><div><LibText as="strong">{session.data?.displayName ?? 'Chưa đăng nhập'}</LibText><LibText>{session.data ? 'Tài khoản nội bộ' : 'Đăng nhập để làm việc'}</LibText></div></div></div>
    </aside>
    <main className="main"><Header currentPage={page} menuOpen={menuOpen} onToggleMenu={() => setMenuOpen(!menuOpen)} onNavigate={navigateToResult}/>
      {page === 'Nguyên liệu' ? <ProductsPage key={target?.nonce ?? 'products'} initialSearch={target?.kind === 'product' ? target.code : undefined}/> : page === 'Kho hàng' ? <WarehousesPage/> : page === 'Phiếu kho' ? <StockDocumentsPage key={target?.nonce ?? 'documents'} openImport={openExcelImport} initialType={target?.kind === 'issue' ? 'issues' : 'receipts'} initialId={target?.kind === 'issue' || target?.kind === 'receipt' ? target.id : undefined} initialBatchId={target?.kind === 'receipt' ? target.detailId ?? undefined : undefined}/> : page === 'Thực đơn' ? <MenuPage key={target?.nonce ?? 'menu'} initialItemId={target?.kind === 'menu' ? target.id : undefined}/> : page === 'Bán hàng' ? <SalesPage key={target?.nonce ?? 'sales'} initialOrderId={target?.kind === 'sale' ? target.id : undefined}/> : page === 'Nhân viên' ? <StaffPage/> : page === 'Báo cáo' ? <ReportsPage/> : page === 'Cài đặt' ? <SettingsPage/> : <div className="content">
        <div className="welcome"><div><div className="eyebrow"><LibText className="green-dot"/> {shop.data?.shopName ?? 'KHÔNG GIAN LÀM VIỆC CỦA BẠN'}</div><LibText as="h1">Chào mừng trở lại <LibText>✳</LibText></LibText><LibText as="p">Mọi thứ trong kho của bạn, gọn gàng ở một nơi.</LibText></div><div className="date-button"><Icon name="clock" size={15}/> Tổng quan hôm nay <LibText>⌄</LibText></div></div>
        <div className="section-heading"><div><LibText as="h2">Tổng quan kho hàng</LibText><LibText as="p">Theo dõi hoạt động và tình trạng kho của bạn.</LibText></div></div>
        <section className="metrics" aria-label="Tổng quan kho hàng">
          <article className="metric-card"><div className="metric-top"><LibText className="metric-icon lavender"><Icon name="box"/></LibText></div><LibText className="metric-label">Tổng sản phẩm</LibText><div className="metric-value">{productsQuery.data?.length ?? '—'} <LibText className="metric-unit">sản phẩm</LibText></div><div className="metric-bottom"><LibText>Danh mục SKU</LibText></div></article>
          <article className="metric-card"><div className="metric-top"><LibText className="metric-icon blue"><Icon name="warehouse"/></LibText></div><LibText className="metric-label">Sản phẩm có tồn</LibText><div className="metric-value">{stockQuery.data ? [...totalByProduct.values()].filter((quantity) => quantity > 0).length : '—'} <LibText className="metric-unit">sản phẩm</LibText></div><div className="metric-bottom"><LibText>Theo lô đã xác nhận</LibText></div></article>
          <article className="metric-card"><div className="metric-top"><LibText className="metric-icon peach"><Icon name="file"/></LibText></div><LibText className="metric-label">Phiếu nhập</LibText><div className="metric-value">{receiptsQuery.data?.length ?? '—'} <LibText className="metric-unit">phiếu</LibText></div><div className="metric-bottom"><LibText>Tổng số phiếu</LibText></div></article>
          <article className="metric-card"><div className="metric-top"><LibText className="metric-icon yellow">!</LibText><LibText className="alert-pill">Cần chú ý</LibText></div><LibText className="metric-label">Dưới mức tồn tối thiểu</LibText><div className="metric-value">{lowStock ?? '—'} <LibText className="metric-unit">sản phẩm</LibText></div></article>
        </section>
        {(productsQuery.error || stockQuery.error || receiptsQuery.error) && <QueryState loading={false} error={productsQuery.error || stockQuery.error || receiptsQuery.error} onRetry={() => { void productsQuery.refetch(); void stockQuery.refetch(); void receiptsQuery.refetch() }}/>} 
        <div className="dashboard-grid"><section id="assistant" className="panel assistant-panel"><div className="panel-header"><div className="panel-heading"><LibText className="ai-icon"><Icon name="sparkle" size={19}/></LibText><div><LibText as="h2">Trợ lý kho AI <LibText className="beta">BETA</LibText></LibText><LibText as="p">Người đồng hành thông minh của bạn</LibText></div></div></div>
          <div className="assistant-intro"><div className="assistant-orb"><Icon name="sparkle" size={24}/></div><LibText as="h3">Xin chào, tôi có thể giúp gì?</LibText><LibText as="p">Hỏi tôi về kho hàng, tạo phiếu hoặc bắt đầu một tác vụ.<br/> Mọi thứ thật đơn giản, chỉ bằng một cuộc trò chuyện.</LibText></div>
          <div className="prompt-grid">{prompts.map((prompt) => <LibButton className="prompt-card" key={prompt.title} onClick={() => { if (prompt.title === 'Nhập từ Excel') { setOpenExcelImport(true); setPage('Phiếu kho'); window.scrollTo({ top: 0 }); return } setInput(prompt.text); document.getElementById('chat-input')?.focus() }}><LibText className="prompt-icon"><Icon name={prompt.icon} size={16}/></LibText><LibText><LibText as="strong">{prompt.title}</LibText><LibText as="small">{prompt.description}</LibText></LibText><Icon name="arrow" size={15}/></LibButton>)}</div>
          {messages.length > 0 && <div className="conversation !max-h-80 sm:!max-h-96" aria-live="polite">{messages.map((message, index) => message.role === 'user' ? <div className="user-message whitespace-pre-wrap break-words" key={index}>{message.content}</div> : <div className="assistant-message" key={index}><LibText className="mini-ai"><Icon name="sparkle" size={14}/></LibText><AssistantMessageContent content={message.content}/></div>)}{chat.isPending && <div className="assistant-message">Đang xử lý...</div>}</div>}
          <form className="chat-form" onSubmit={submit}><label className="sr-only" htmlFor="chat-input">Nhắn cho trợ lý AI</label><LibInput id="chat-input" value={input} onChange={(event) => setInput(event.target.value)} placeholder="Hỏi tôi bất cứ điều gì về kho hàng..."/><div className="chat-tools"><LibButton type="button" className="attach" onClick={() => { setOpenExcelImport(true); setPage('Phiếu kho'); window.scrollTo({ top: 0 }) }} aria-label="Đính kèm file"><Icon name="clip" size={16}/> <LibText>Đính kèm</LibText></LibButton><LibText className="chat-hint">AI có thể mắc lỗi. Vui lòng kiểm tra thông tin.</LibText><LibButton type="submit" className="send" aria-label="Gửi tin nhắn"><Icon name="arrow" size={18}/></LibButton></div></form>
        </section><div className="right-column"><section className="panel activity-panel"><div className="block-heading"><div><LibText as="h2">Phiếu nhập gần đây</LibText><LibText as="p">Các phiếu mới nhất</LibText></div><LibButton className="text-button" onClick={() => chooseNav('Phiếu kho')}>Xem tất cả <Icon name="arrow" size={14}/></LibButton></div><div className="activity-list">{receiptsQuery.isPending ? <LibText as="p" className="py-4 text-xs text-[#858797]">Đang tải...</LibText> : !receiptsQuery.error && recent.length === 0 ? <LibText as="p" className="py-4 text-xs text-[#858797]">Chưa có phiếu nhập.</LibText> : recent.map((item) => <div className="activity" key={item.code}><LibText className="activity-icon down">↙</LibText><div className="activity-info"><div><LibText as="strong">{item.code}</LibText><LibLabel type={item.statusType}>{item.status}</LibLabel></div><LibText as="p">{item.type} · {item.name}</LibText><LibText as="small">{item.date}</LibText></div></div>)}</div><LibButton className="activity-footer" onClick={() => chooseNav('Phiếu kho')}>Xem phiếu nhập <Icon name="arrow" size={14}/></LibButton></section>
          </div></div>
        <footer><LibText>© 2026 Stockwise. Quản lý kho, thật đơn giản.</LibText><LibText>Được thiết kế cho công việc của bạn <LibText className="footer-spark">✳</LibText></LibText></footer>
      </div>}</main></div>
}
export default App
