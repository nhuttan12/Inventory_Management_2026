import { useEffect, useRef, useState } from 'react'
import { LoginModal } from '../../../features/auth/components/LoginModal'
import { Icon } from '../../../shared/components/Icon/Icon'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { useLogout, useSession } from '../../../features/auth/queries/useSession'
import { useGlobalSearch } from '../../../features/search/queries/useGlobalSearch'
import { useMarkNotificationRead, useNotifications, useNotificationSocket } from '../../../features/notifications/queries/useNotifications'
import type { components } from '../../../shared/api/generated/schema'

export type SearchTarget = { kind: string; id: string; code?: string; detailId?: string | null }
type HeaderProps = { menuOpen: boolean; onToggleMenu: () => void; onNavigate: (target: SearchTarget) => void; currentPage: string }

export function Header({ menuOpen, onToggleMenu, onNavigate, currentPage }: HeaderProps) {
  const [activeModal, setActiveModal] = useState<'notifications' | 'login' | 'account' | null>(null)
  const session = useSession()
  const logout = useLogout()
  const [searchOpen, setSearchOpen] = useState(false)
  const searchRef = useRef<HTMLDivElement>(null)
  const [query, setQuery] = useState('')
  const [debounced, setDebounced] = useState('')
  const normalizedQuery = query.trim().toLocaleLowerCase('vi')
  useEffect(() => { const timer = window.setTimeout(() => setDebounced(query.trim()), 250); return () => window.clearTimeout(timer) }, [query])
  const search = useGlobalSearch(debounced, searchOpen && !!session.data)
  const notifications = useNotifications(session.data?.id)
  const markRead = useMarkNotificationRead(session.data?.id)
  useNotificationSocket(session.data?.id, notifications.isSuccess)
  const unread = notifications.data?.filter((item) => !item.readAt).length ?? 0
  const names: Record<string, string> = { product: 'Nguyên liệu', receipt: 'Phiếu nhập', issue: 'Phiếu xuất', menu: 'Món', sale: 'Đơn bán' }
  const go = (target: SearchTarget) => { setSearchOpen(false); setActiveModal(null); onNavigate(target) }
  const openNotification = async (item: components['schemas']['NotificationDto']) => {
    if (!item.readAt) { try { await markRead.mutateAsync(item.id) } catch { return } }
    go({ kind: item.kind, id: item.entityId, detailId: item.detailId })
  }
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
            <label className="sr-only" htmlFor="header-search">Tìm mã hoặc tên</label>
            <LibInput type="search" id="header-search" autoFocus maxLength={100} value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Tìm món, nguyên liệu, phiếu..." className="h-10 pr-10 text-[13px]"/>
            <LibButton aria-label="Đóng tìm kiếm" onClick={() => setSearchOpen(false)} className="absolute right-2 top-1 grid size-8 place-items-center rounded-md text-xl text-[#858797] hover:bg-[#f0effd]">×</LibButton>
            <div className="absolute left-0 right-0 top-full z-30 mt-2 max-h-64 overflow-y-auto rounded-lg border border-[#e9eaf0] bg-white px-4 shadow-lg" aria-live="polite">
              {!session.data ? <LibText as="p" className="py-4 text-xs text-[#858797]">Đăng nhập để tìm kiếm.</LibText> : !normalizedQuery ? <LibText as="p" className="py-4 text-xs text-[#858797]">Nhập mã hoặc tên để tìm kiếm.</LibText> : debounced !== query.trim() || search.isFetching ? <LibText as="p" className="py-4 text-xs text-[#858797]">Đang tìm...</LibText> : search.error ? <LibText as="p" role="alert" className="py-4 text-xs text-red-600">{search.error.message}</LibText> : !search.data?.length ? <LibText as="p" className="py-4 text-xs text-[#858797]">Không tìm thấy kết quả phù hợp.</LibText> : <><ul className="divide-y divide-[#f0f0f4]">{search.data.map((item) => <li key={`${item.kind}-${item.id}`}><LibButton onClick={() => go(item)} className="w-full rounded-lg py-3 text-left hover:bg-[#f8f8fd]"><LibText as="strong" className="block break-words text-xs text-[#343544]">{item.name || item.code}</LibText><LibText as="small" className="mt-1 block break-words text-xs text-[#858797]">{names[item.kind] ?? item.kind} · {item.code}</LibText></LibButton></li>)}</ul>{search.data.length === 100 && <LibText as="p" className="py-3 text-xs text-[#858797]">Hiển thị 100 kết quả đầu tiên. Hãy nhập cụ thể hơn.</LibText>}</>}
            </div>
          </> : <LibButton className="icon-button" aria-label="Tìm kiếm" aria-expanded={false} onClick={() => { setQuery(''); setSearchOpen(true) }}><Icon name="search"/></LibButton>}
        </div>
        <LibButton className="icon-button relative" aria-label={unread ? `Thông báo, ${unread} chưa đọc` : 'Thông báo'} onClick={() => { markRead.reset(); setActiveModal('notifications') }}><Icon name="bell"/>{unread > 0 && <LibText className="absolute -right-1 -top-1 grid min-h-4 min-w-4 place-items-center rounded-full bg-[#d85b66] px-1 text-[9px] font-bold text-white">{unread > 99 ? '99+' : unread}</LibText>}</LibButton>
        {session.isPending ? <LibButton className="login-trigger opacity-60" disabled>Đang kiểm tra...</LibButton> : session.isError ? <LibButton className="login-trigger" onClick={() => void session.refetch()}>Thử lại phiên</LibButton> : session.data ? <LibButton className="login-trigger max-w-36 truncate" onClick={() => { logout.reset(); setActiveModal('account') }}>{session.data.displayName}</LibButton> : <LibButton className="login-trigger" onClick={() => setActiveModal('login')}>Đăng nhập</LibButton>}
      </div>
    </header>
    {activeModal === 'notifications' && <Modal open title="Thông báo" onClose={closeModal}>
      {!session.data ? <LibText as="p" className="py-8 text-center text-sm text-[#858797]">Đăng nhập để xem thông báo.</LibText> : notifications.isPending ? <LibText as="p" className="py-8 text-center text-sm text-[#858797]">Đang tải thông báo...</LibText> : notifications.error ? <div className="py-8 text-center"><LibText as="p" role="alert" className="text-sm text-red-600">{notifications.error.message}</LibText><LibButton onClick={() => void notifications.refetch()} className="mt-3 text-sm text-[#625ccb]">Thử lại</LibButton></div> : !notifications.data.length ? <LibText as="p" className="py-8 text-center text-sm text-[#858797]">Chưa có thông báo.</LibText> : <div className="mt-4 max-h-[60vh] space-y-2 overflow-y-auto">{notifications.data.map((item) => <LibButton key={item.id} onClick={() => void openNotification(item)} className={`w-full rounded-xl border px-4 py-3 text-left ${item.readAt ? 'border-[#eceef2] bg-white' : 'border-[#e1dff8] bg-[#f7f6ff]'}`}><div className="flex items-center justify-between gap-2"><LibText as="strong" className="text-sm text-[#343544]">{item.title}</LibText>{!item.readAt && <LibText className="shrink-0 text-xs font-semibold text-[#625ccb]">Mới</LibText>}</div><LibText as="p" className="mt-1 text-xs text-[#666877]">{item.body}</LibText><LibText as="p" className="mt-2 text-xs text-[#999aa8]">{new Date(item.createdAt).toLocaleString('vi-VN')}</LibText></LibButton>)}<LibText as="p" className="py-2 text-center text-xs text-[#999aa8]">Hiển thị tối đa 100 thông báo gần nhất.</LibText></div>}
      {markRead.error && <LibText as="p" role="alert" className="mt-2 text-xs text-red-600">{markRead.error.message}</LibText>}
    </Modal>}
    {activeModal === 'login' && <LoginModal open onClose={closeModal}/>}
    {activeModal === 'account' && session.data && <Modal open title="Tài khoản" onClose={closeModal}>
      <LibText as="p" className="mt-4 text-sm font-semibold text-[#343544]">{session.data.displayName}</LibText>
      {logout.error && <LibText as="p" role="alert" className="mt-3 text-xs text-red-600">{logout.error.message}</LibText>}
      <LibButton disabled={logout.isPending} onClick={async () => { try { await logout.mutateAsync(); closeModal() } catch { /* Hiển thị lỗi trong hộp thoại. */ } }} className="mt-5 w-full rounded-lg bg-[#6d67d4] px-4 py-3 text-sm font-semibold text-white disabled:opacity-50">{logout.isPending ? 'Đang đăng xuất...' : 'Đăng xuất'}</LibButton>
    </Modal>}
  </>
}
