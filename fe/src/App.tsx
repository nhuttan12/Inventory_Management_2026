import { Icon, type IconName } from './shared/components/Icon/Icon'
import { Header } from './app/components/Header/Header'
import { LibText } from './shared/components/LibText/LibText'
import { LibButton } from './shared/components/LibButton/LibButton'
import { LibLabel, type LibLabelType } from './shared/components/LibLabel/LibLabel'
import { useState, type FormEvent } from 'react'
import './App.css'
import { useSendChatMessage } from './features/ai-chat/queries/useSendChatMessage'
import type { ChatMessage } from './features/ai-chat/api/chatApi'
import { useToast } from './shared/components/Toast/ToastContext'
import { ProductsPage } from './features/products/pages/ProductsPage'
import { WarehousesPage } from './features/warehouses/pages/WarehousesPage'
import { StockDocumentsPage } from './features/stock-documents/pages/StockDocumentsPage'

const nav: { label: string; icon: IconName }[] = [{ label: 'Tổng quan', icon: 'grid' }, { label: 'Sản phẩm', icon: 'box' }, { label: 'Kho hàng', icon: 'warehouse' }, { label: 'Phiếu kho', icon: 'file' }, { label: 'Trợ lý AI', icon: 'sparkle' }]
const prompts: { title: string; description: string; icon: IconName; text: string }[] = [
  { title: 'Tra cứu tồn kho', description: 'Kiểm tra số lượng sản phẩm', icon: 'search', text: 'Kiểm tra tồn kho sản phẩm SP001' },
  { title: 'Tạo phiếu nhập', description: 'Nhập hàng bằng hội thoại', icon: 'plus', text: 'Tôi muốn tạo phiếu nhập kho' },
  { title: 'Nhập từ Excel', description: 'Tải mẫu và nhập hàng loạt', icon: 'file', text: 'Tôi muốn tải mẫu Excel nhập kho' },
  { title: 'Tìm phiếu kho', description: 'Xem lại lịch sử giao dịch', icon: 'clock', text: 'Cho tôi xem các phiếu nhập gần đây' },
]
const recent: { code: string; type: string; name: string; date: string; status: string; statusType: LibLabelType; down: boolean }[] = [{ code: 'PN-2026-089', type: 'Nhập kho', name: 'Phụ kiện máy tính', date: 'Hôm nay, 09:42', status: 'Hoàn thành', statusType: 'completed', down: true }, { code: 'PX-2026-032', type: 'Xuất kho', name: 'Thiết bị văn phòng', date: 'Hôm qua, 16:20', status: 'Hoàn thành', statusType: 'completed', down: false }, { code: 'PN-2026-088', type: 'Nhập kho', name: 'Vật tư đóng gói', date: 'Hôm qua, 10:15', status: 'Bản nháp', statusType: 'neutral', down: true }]

function App() {
  const [input, setInput] = useState('')
  const [messages, setMessages] = useState<ChatMessage[]>([])
  const chat = useSendChatMessage()
  const [menuOpen, setMenuOpen] = useState(() => window.matchMedia('(min-width: 701px)').matches)
  const [page, setPage] = useState('Tổng quan')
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
    if (window.matchMedia('(max-width: 700px)').matches) setMenuOpen(false)
    if (label === 'Trợ lý AI') {
      setPage('Tổng quan')
      window.setTimeout(() => document.getElementById('assistant')?.scrollIntoView({ behavior: 'smooth' }), 0)
      return
    }
    setPage(label)
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }
  return <div className={`app-shell ${menuOpen ? 'menu-is-open' : 'menu-is-closed'}`}>
    {menuOpen && <LibButton className="sidebar-backdrop" onClick={() => setMenuOpen(false)} aria-label="Đóng menu" tabIndex={-1}/>}
    <aside id="main-sidebar" className={`sidebar ${menuOpen ? 'sidebar-open' : ''}`} inert={!menuOpen}>
      <div className="sidebar-brand-row">
        <div className="brand"><LibText className="brand-mark"><Icon name="box" size={21}/></LibText><LibText>stock<LibText className="brand-light">wise</LibText><LibText as="small">WAREHOUSE WORKSPACE</LibText></LibText></div>
        <LibButton className="sidebar-close" aria-label="Đóng menu" onClick={() => setMenuOpen(false)}><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"/></svg></LibButton>
      </div>
      <div className="nav-label">KHÔNG GIAN LÀM VIỆC</div><nav className="nav">{nav.map((item) => <LibButton key={item.label} className={item.label === page ? 'nav-item active' : 'nav-item'} aria-current={item.label === page ? 'page' : undefined} onClick={() => chooseNav(item.label)}><Icon name={item.icon}/><LibText>{item.label}</LibText>{item.label === 'Trợ lý AI' && <LibText className="nav-new">MỚI</LibText>}</LibButton>)}</nav>
      <div className="sidebar-bottom"><LibButton className="nav-item" onClick={() => setNotice('Cài đặt sẽ được phát triển ở giai đoạn tiếp theo.')}><Icon name="settings"/><LibText>Cài đặt</LibText></LibButton><div className="profile"><div className="avatar">NT</div><div><LibText as="strong">Người dùng</LibText><LibText>Quản trị viên</LibText></div><LibText className="profile-dots">···</LibText></div></div>
    </aside>
    <main className="main"><Header currentPage={page} menuOpen={menuOpen} onToggleMenu={() => setMenuOpen(!menuOpen)} recentDocuments={recent}/>
      {page === 'Sản phẩm' ? <ProductsPage/> : page === 'Kho hàng' ? <WarehousesPage/> : page === 'Phiếu kho' ? <StockDocumentsPage/> : <div className="content">
        <div className="welcome"><div><div className="eyebrow"><LibText className="green-dot"/> KHÔNG GIAN LÀM VIỆC CỦA BẠN</div><LibText as="h1">Chào mừng trở lại <LibText>✳</LibText></LibText><LibText as="p">Mọi thứ trong kho của bạn, gọn gàng ở một nơi.</LibText></div><div className="date-button"><Icon name="clock" size={15}/> Tổng quan hôm nay <LibText>⌄</LibText></div></div>
        <div className="section-heading"><div><LibText as="h2">Tổng quan kho hàng</LibText><LibText as="p">Theo dõi hoạt động và tình trạng kho của bạn.</LibText></div></div>
        <section className="metrics" aria-label="Tổng quan kho hàng">
          <article className="metric-card"><div className="metric-top"><LibText className="metric-icon lavender"><Icon name="box"/></LibText><LibText className="metric-dots">···</LibText></div><LibText className="metric-label">Tổng sản phẩm</LibText><div className="metric-value">03 <LibText className="metric-unit">sản phẩm</LibText></div><div className="metric-bottom"><LibText>3 SKU</LibText></div></article>
          <article className="metric-card"><div className="metric-top"><LibText className="metric-icon blue"><Icon name="warehouse"/></LibText><LibText className="metric-dots">···</LibText></div><LibText className="metric-label">Lô đã nhập</LibText><div className="metric-value">02 <LibText className="metric-unit">lô</LibText></div><div className="metric-bottom"><LibText>theo đợt đã xác nhận</LibText></div></article>
          <article className="metric-card"><div className="metric-top"><LibText className="metric-icon peach"><Icon name="file"/></LibText><LibText className="metric-dots">···</LibText></div><LibText className="metric-label">Phiếu trong tháng</LibText><div className="metric-value">01 <LibText className="metric-unit">phiếu</LibText></div><div className="metric-bottom"><LibText>1 phiếu nhập</LibText></div></article>
          <article className="metric-card"><div className="metric-top"><LibText className="metric-icon yellow">!</LibText><LibText className="alert-pill">Cần chú ý</LibText></div><LibText className="metric-label">Sắp hết hàng</LibText><div className="metric-value">00 <LibText className="metric-unit">sản phẩm</LibText></div><div className="metric-bottom"><LibText>Đang dưới mức tồn tối thiểu</LibText></div></article>
        </section>
        <div className="dashboard-grid"><section id="assistant" className="panel assistant-panel"><div className="panel-header"><div className="panel-heading"><LibText className="ai-icon"><Icon name="sparkle" size={19}/></LibText><div><LibText as="h2">Trợ lý kho AI <LibText className="beta">BETA</LibText></LibText><LibText as="p">Người đồng hành thông minh của bạn</LibText></div></div></div>
          <div className="assistant-intro"><div className="assistant-orb"><Icon name="sparkle" size={24}/></div><LibText as="h3">Xin chào, tôi có thể giúp gì?</LibText><LibText as="p">Hỏi tôi về kho hàng, tạo phiếu hoặc bắt đầu một tác vụ.<br/> Mọi thứ thật đơn giản, chỉ bằng một cuộc trò chuyện.</LibText></div>
          <div className="prompt-grid">{prompts.map((prompt) => <LibButton className="prompt-card" key={prompt.title} onClick={() => { setInput(prompt.text); document.getElementById('chat-input')?.focus() }}><LibText className="prompt-icon"><Icon name={prompt.icon} size={16}/></LibText><LibText><LibText as="strong">{prompt.title}</LibText><LibText as="small">{prompt.description}</LibText></LibText><Icon name="arrow" size={15}/></LibButton>)}</div>
          {messages.length > 0 && <div className="conversation" aria-live="polite">{messages.map((message, index) => message.role === 'user' ? <div className="user-message" key={index}>{message.content}</div> : <div className="assistant-message" key={index}><LibText className="mini-ai"><Icon name="sparkle" size={14}/></LibText><LibText>{message.content}</LibText></div>)}{chat.isPending && <div className="assistant-message">Đang xử lý...</div>}</div>}
          <form className="chat-form" onSubmit={submit}><label className="sr-only" htmlFor="chat-input">Nhắn cho trợ lý AI</label><input id="chat-input" value={input} onChange={(event) => setInput(event.target.value)} placeholder="Hỏi tôi bất cứ điều gì về kho hàng..."/><div className="chat-tools"><LibButton type="button" className="attach" onClick={() => setNotice('Tải file Excel sẽ được hỗ trợ khi kết nối backend.')} aria-label="Đính kèm file"><Icon name="clip" size={16}/> <LibText>Đính kèm</LibText></LibButton><LibText className="chat-hint">AI có thể mắc lỗi. Vui lòng kiểm tra thông tin.</LibText><LibButton type="submit" className="send" aria-label="Gửi tin nhắn"><Icon name="arrow" size={18}/></LibButton></div></form>
        </section><div className="right-column"><section className="panel activity-panel"><div className="block-heading"><div><LibText as="h2">Hoạt động gần đây</LibText><LibText as="p">Các phiếu kho mới nhất</LibText></div><LibButton className="text-button" onClick={() => setNotice('Danh sách phiếu kho sẽ được phát triển sau.')}>Xem tất cả <Icon name="arrow" size={14}/></LibButton></div><div className="activity-list">{recent.map((item) => <div className="activity" key={item.code}><LibText className={`activity-icon ${item.down ? 'down' : 'up'}`}>{item.down ? '↙' : '↗'}</LibText><div className="activity-info"><div><LibText as="strong">{item.code}</LibText><LibLabel type={item.statusType}>{item.status}</LibLabel></div><LibText as="p">{item.type} · {item.name}</LibText><LibText as="small">{item.date}</LibText></div></div>)}</div><LibButton className="activity-footer" onClick={() => setNotice('Lịch sử hoạt động sẽ được kết nối khi có dữ liệu thực.')}>Xem lịch sử hoạt động <Icon name="arrow" size={14}/></LibButton></section>
          </div></div>
        <footer><LibText>© 2026 Stockwise. Quản lý kho, thật đơn giản.</LibText><LibText>Được thiết kế cho công việc của bạn <LibText className="footer-spark">✳</LibText></LibText></footer>
      </div>}</main></div>
}
export default App
