import { useState } from 'react'
import { useSession } from '../../auth/queries/useSession'
import { Icon } from '../../../shared/components/Icon/Icon'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibLabel } from '../../../shared/components/LibLabel/LibLabel'
import { LibTable, type LibTableColumn } from '../../../shared/components/LibTable/LibTable'
import { LibText } from '../../../shared/components/LibText/LibText'
import { QueryState } from '../../../shared/components/QueryState/QueryState'
import type { components } from '../../../shared/api/generated/schema'
import { useStaff } from '../queries/useStaff'
import { StaffModal } from '../components/StaffModal'
import { RoleModal } from '../components/RoleModal'

type Staff = components['schemas']['StaffDto']
const columns: LibTableColumn<Staff>[] = [
  { key: 'name', title: 'Nhân viên', render: (item) => <div><LibText as="strong" className="block text-[#343544]">{item.displayName}</LibText><LibText as="small" className="mt-1 block text-[#999aa8]">{item.userName}</LibText></div> },
  { key: 'role', title: 'Vai trò', render: (item) => item.roles.map((role) => role.name).join(', ') || 'Chưa có vai trò' },
  { key: 'status', title: 'Trạng thái', render: (item) => <LibLabel type={item.isActive ? 'completed' : 'neutral'}>{item.isActive ? 'Đang hoạt động' : 'Đã khóa'}</LibLabel> },
]

export function StaffPage() {
  const session = useSession(); const staff = useStaff(session.data?.id); const [search, setSearch] = useState('')
  const [editing, setEditing] = useState<Staff | 'new'>()
  const [editingRoles, setEditingRoles] = useState(false)
  const staffColumns: LibTableColumn<Staff>[] = [...columns, { key: 'actions', title: 'Thao tác', render: (item) => <LibButton disabled={item.id === session.data?.id} onClick={() => setEditing(item)} className="rounded-lg px-3 py-2 text-xs font-semibold text-[#625ccb] disabled:opacity-40">Chỉnh sửa</LibButton> }]
  const items = staff.data ?? []
  const filtered = items.filter((item) => `${item.displayName} ${item.userName} ${item.roles.map((role) => role.name).join(' ')}`.toLocaleLowerCase('vi').includes(search.trim().toLocaleLowerCase('vi')))
  const roleCount = new Set(items.flatMap((item) => item.roles.map((role) => role.code))).size
  return <section className="mx-auto max-w-[1500px] px-4 pb-12 pt-8 sm:px-8 lg:px-10"><div className="flex flex-wrap items-start gap-4"><div className="grid size-11 shrink-0 place-items-center rounded-xl bg-[#efedfd] text-[#6d67d4]"><Icon name="users" size={21}/></div><div><LibText as="h1" className="text-2xl font-bold tracking-tight text-[#242535]">Nhân viên</LibText><LibText as="p" className="mt-2 text-[13px] text-[#858797]">Theo dõi tài khoản và vai trò làm việc trong quán.</LibText></div><div className="ml-auto flex flex-wrap gap-2"><LibButton disabled={!session.data || !!staff.error} onClick={() => setEditingRoles(true)} className="min-h-10 rounded-lg border border-[#e9eaf0] bg-white px-4 text-sm font-semibold text-[#625ccb] disabled:opacity-50">Vai trò và quyền</LibButton><LibButton disabled={!session.data || !!staff.error} onClick={() => setEditing('new')} className="min-h-10 rounded-lg bg-[#6d67d4] px-4 text-sm font-semibold text-white disabled:opacity-50">+ Thêm nhân viên</LibButton></div></div>
    {session.isPending ? <QueryState loading error={null} onRetry={() => void session.refetch()}/> : session.isError ? <QueryState loading={false} error={session.error} onRetry={() => void session.refetch()}/> : !session.data ? <div className="mt-7 rounded-xl border border-[#eceef2] bg-white p-8 text-center text-sm text-[#858797]">Đăng nhập để xem nhân viên.</div> : staff.isPending || staff.error ? <QueryState loading={staff.isPending} error={staff.error} onRetry={() => void staff.refetch()}/> : <><div className="mt-7 grid gap-3 sm:grid-cols-3">{[{ name: 'Tài khoản', value: items.length }, { name: 'Đang hoạt động', value: items.filter((item) => item.isActive).length }, { name: 'Vai trò', value: roleCount }].map((card) => <div key={card.name} className="rounded-xl border border-[#eceef2] bg-white p-4"><LibText as="p" className="text-xs text-[#858797]">{card.name}</LibText><LibText as="p" className="mt-2 text-2xl font-bold text-[#242535]">{card.value}</LibText></div>)}</div><div className="mt-6 overflow-hidden rounded-xl border border-[#eceef2] bg-white"><div className="flex flex-wrap items-center justify-between gap-3 p-5"><div><LibText as="h2" className="text-sm font-semibold">Danh sách nhân viên</LibText><LibText as="p" className="mt-1 text-xs text-[#858797]">{filtered.length} kết quả</LibText></div><label className="w-full sm:w-64"><LibText className="sr-only">Tìm nhân viên</LibText><LibInput type="search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm tên hoặc vai trò..."/></label></div><div className="hidden sm:block"><LibTable ariaLabel="Danh sách nhân viên" columns={staffColumns} rows={filtered} getRowKey={(item) => item.id}/></div><div className="grid gap-2 px-4 pb-4 sm:hidden">{filtered.map((item) => <div key={item.id} className="rounded-lg border border-[#eeeef4] p-3"><div className="flex items-start justify-between gap-2"><LibText as="strong" className="text-sm text-[#343544]">{item.displayName}</LibText><LibLabel type={item.isActive ? 'completed' : 'neutral'}>{item.isActive ? 'Đang hoạt động' : 'Đã khóa'}</LibLabel></div><LibText as="p" className="mt-1 text-xs text-[#999aa8]">{item.userName}</LibText><LibText as="p" className="mt-3 text-xs text-[#666877]">{item.roles.map((role) => role.name).join(', ') || 'Chưa có vai trò'}</LibText><LibButton disabled={item.id === session.data?.id} onClick={() => setEditing(item)} className="mt-2 min-h-9 text-xs font-semibold text-[#625ccb] disabled:opacity-40">Chỉnh sửa</LibButton></div>)}{!filtered.length && <LibText as="p" className="py-10 text-center text-xs text-[#858797]">Không tìm thấy nhân viên phù hợp.</LibText>}</div></div></>}
    {editingRoles && <RoleModal onClose={() => setEditingRoles(false)}/>}
    {editing && <StaffModal key={editing === 'new' ? 'new' : editing.id} staff={editing === 'new' ? undefined : editing} onClose={() => setEditing(undefined)}/>}
  </section>
}
