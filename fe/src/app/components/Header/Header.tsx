import { useEffect, useRef, useState } from 'react'
import { LoginModal } from '../../../features/auth/components/LoginModal'
import { Icon } from '../../../shared/components/Icon/Icon'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { useLogout, useSession } from '../../../features/auth/queries/useSession'

type RecentDocument = { code: string; name: string; type: string }
type HeaderProps = { menuOpen: boolean; onToggleMenu: () => void; recentDocuments: RecentDocument[]; currentPage: string }

export function Header({ menuOpen, onToggleMenu, recentDocuments, currentPage }: HeaderProps) {
  const [activeModal, setActiveModal] = useState<'notifications' | 'login' | 'account' | null>(null)
  const session = useSession()
  const logout = useLogout()
  const [searchOpen, setSearchOpen] = useState(false)
  const searchRef = useRef<HTMLDivElement>(null)
  const [query, setQuery] = useState('')
  const normalizedQuery = query.trim().toLocaleLowerCase('vi')
  const results = normalizedQuery ? recentDocuments.filter((item) =>
    `${item.code} ${item.name} ${item.type}`.toLocaleLowerCase('vi').includes(normalizedQuery),
  ) : []
  const closeModal = () => setActiveModal(null)
  useEffect(() => {
    if (!searchOpen) return
    const closeOnOutside = (event: PointerEvent) => {
      if (!searchRef.current?.contains(event.target as Node)) setSearchOpen(false)
    }
    const closeOnEscape = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setSearchOpen(false)
    }
    document.addEventListener('pointerdown', closeOnOutside)
    document.addEventListener('keydown', closeOnEscape)
    return () => { document.removeEventListener('pointerdown', closeOnOutside); document.removeEventListener('keydown', closeOnEscape) }
  }, [searchOpen])

  return <>
    <header className="topbar sticky top-0 z-[8] !bg-white">
      <div className="breadcrumb">
        <LibButton className="mobile-menu icon-button" aria-label={menuOpen ? 'Đóng menu' : 'Mở menu'} aria-expanded={menuOpen} aria-controls="main-sidebar" onClick={onToggleMenu}><Icon name="menu"/></LibButton>
        <LibText>Workspace</LibText><Icon name="chevron" size={13}/><LibText as="strong">{currentPage}</LibText>
      </div>
      <div className="top-actions">
        <div ref={searchRef} className={searchOpen ? 'absolute inset-x-3 top-3 z-20 rounded-lg bg-white sm:relative sm:inset-auto sm:w-72' : 'relative'}>
          {searchOpen ? <>
            <label className="sr-only" htmlFor="header-search">Tìm theo mã hoặc tên phiếu</label>
            <LibInput type="search" id="header-search" autoFocus value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Tìm mã phiếu hoặc tên hàng..." className="h-10 pr-10 text-[13px]"/>
            <LibButton aria-label="Đóng tìm kiếm" onClick={() => setSearchOpen(false)} className="absolute right-2 top-1 grid size-8 place-items-center rounded-md text-xl text-[#858797] hover:bg-[#f0effd]">×</LibButton>
            <div className="absolute left-0 right-0 top-full z-30 mt-2 max-h-64 overflow-y-auto rounded-lg border border-[#e9eaf0] bg-white px-4 shadow-lg" aria-live="polite">
              {!normalizedQuery ? <LibText as="p" className="py-4 text-xs text-[#858797]">Nhập từ khóa để tìm phiếu.</LibText> : results.length === 0 ? <LibText as="p" className="py-4 text-xs text-[#858797]">Không tìm thấy phiếu phù hợp.</LibText> : <ul className="divide-y divide-[#f0f0f4]">{results.map((item) => <li key={item.code} className="py-3"><LibText as="strong" className="block text-xs text-[#343544]">{item.code}</LibText><LibText as="small" className="mt-1 block text-xs text-[#858797]">{item.type} · {item.name}</LibText></li>)}</ul>}
            </div>
          </> : <LibButton className="icon-button" aria-label="Tìm kiếm" aria-expanded={false} onClick={() => { setQuery(''); setSearchOpen(true) }}><Icon name="search"/></LibButton>}
        </div>
        <LibButton className="icon-button" aria-label="Thông báo" onClick={() => setActiveModal('notifications')}><Icon name="bell"/></LibButton>
        {session.isPending ? <LibButton className="login-trigger opacity-60" disabled>Đang kiểm tra...</LibButton> : session.isError ? <LibButton className="login-trigger" onClick={() => void session.refetch()}>Thử lại phiên</LibButton> : session.data ? <LibButton className="login-trigger max-w-36 truncate" onClick={() => { logout.reset(); setActiveModal('account') }}>{session.data.displayName}</LibButton> : <LibButton className="login-trigger" onClick={() => setActiveModal('login')}>Đăng nhập</LibButton>}
      </div>
    </header>
    {activeModal === 'notifications' && <Modal open title="Thông báo" onClose={closeModal}>
      <div className="py-9 text-center"><div className="mx-auto mb-4 grid size-12 place-items-center rounded-2xl bg-[#f0effd] text-[#746ed0]"><Icon name="bell" size={22}/></div><LibText as="p" className="text-sm font-semibold text-[#343544]">Chưa có thông báo</LibText><LibText as="p" className="mt-2 text-xs leading-relaxed text-[#858797]">Thông báo sẽ xuất hiện tại đây khi chức năng được kết nối.</LibText></div>
    </Modal>}
    {activeModal === 'login' && <LoginModal open onClose={closeModal}/>}
    {activeModal === 'account' && session.data && <Modal open title="Tài khoản" onClose={closeModal}>
      <LibText as="p" className="mt-4 text-sm font-semibold text-[#343544]">{session.data.displayName}</LibText>
      {logout.error && <LibText as="p" role="alert" className="mt-3 text-xs text-red-600">{logout.error.message}</LibText>}
      <LibButton disabled={logout.isPending} onClick={async () => { try { await logout.mutateAsync(); closeModal() } catch { /* Hiển thị lỗi trong hộp thoại. */ } }} className="mt-5 w-full rounded-lg bg-[#6d67d4] px-4 py-3 text-sm font-semibold text-white disabled:opacity-50">{logout.isPending ? 'Đang đăng xuất...' : 'Đăng xuất'}</LibButton>
    </Modal>}
  </>
}
