import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import type { components } from '../../../shared/api/generated/schema'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibChoice } from '../../../shared/components/LibChoice/LibChoice'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'

type Staff = components['schemas']['StaffDto']
export function StaffModal({ staff, onClose }: { staff?: Staff; onClose: () => void }) {
  const [username, setUsername] = useState('')
  const [displayName, setDisplayName] = useState(staff?.displayName ?? '')
  const [password, setPassword] = useState('')
  const [active, setActive] = useState(staff?.isActive ?? true)
  const [roles, setRoles] = useState(staff?.roles.map((role) => role.code) ?? [])
  const client = useQueryClient(); const toast = useToast()
  const roleQuery = useQuery({ queryKey: ['staff', 'roles'], queryFn: async ({ signal }) => { const { data, error, response } = await api.GET('/api/staff/roles', { signal }); if (!response.ok || !data) throw apiError(error); return data } })
  const save = useMutation({ mutationFn: async () => {
    const headers = { 'X-Requested-With': 'XMLHttpRequest' }
    const result = staff ? await api.PUT('/api/staff/{id}', { params: { path: { id: staff.id } }, headers, body: { displayName: displayName.trim(), isActive: active, roles } }) : await api.POST('/api/staff', { headers, body: { userName: username.trim(), displayName: displayName.trim(), password, roles } })
    if (!result.response.ok) throw apiError(result.error)
  }, onSuccess: async () => { await client.invalidateQueries({ queryKey: ['staff'] }); toast('Đã lưu nhân viên.', 'success'); onClose() } })
  const submit = (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); if (displayName.trim() && roles.length && (staff || (username.trim() && password.length >= 8))) save.mutate() }
  return <Modal open title={staff ? 'Chỉnh sửa nhân viên' : 'Thêm nhân viên'} onClose={onClose}><form onSubmit={submit} className="mt-5 grid gap-4"><label className="grid gap-2 text-sm">Tên hiển thị<LibInput required maxLength={200} value={displayName} onChange={(event) => setDisplayName(event.target.value)}/></label>{!staff && <><label className="grid gap-2 text-sm">Tên đăng nhập<LibInput required maxLength={100} value={username} onChange={(event) => setUsername(event.target.value)}/></label><label className="grid gap-2 text-sm">Mật khẩu khởi tạo<LibInput type="password" required minLength={8} maxLength={1024} value={password} onChange={(event) => setPassword(event.target.value)}/></label></>}{staff && <label className="flex items-center gap-2 text-sm"><LibChoice type="checkbox" checked={active} onChange={(event) => setActive(event.target.checked)}/>Tài khoản hoạt động</label>}<fieldset className="grid gap-2"><legend className="mb-2 text-sm">Vai trò</legend>{roleQuery.isPending ? <LibText className="text-xs">Đang tải...</LibText> : roleQuery.error ? <LibText role="alert" className="text-xs text-red-600">Không thể tải danh sách vai trò.</LibText> : roleQuery.data.map((role) => <label key={role.id} className="flex min-h-9 items-center gap-2 text-sm"><LibChoice type="checkbox" checked={roles.includes(role.code)} onChange={(event) => setRoles((current) => event.target.checked ? [...current, role.code] : current.filter((code) => code !== role.code))}/>{role.name}</label>)}</fieldset>{save.error && <LibText role="alert" className="text-xs text-red-600">{save.error.message}</LibText>}<LibButton type="submit" disabled={save.isPending || roleQuery.isPending || !roles.length} className="min-h-11 rounded-lg bg-[#6d67d4] text-sm font-semibold text-white disabled:opacity-50">{save.isPending ? 'Đang lưu...' : 'Lưu nhân viên'}</LibButton></form></Modal>
}
