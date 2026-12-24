import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, apiError } from '../../../shared/api/client'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibChoice } from '../../../shared/components/LibChoice/LibChoice'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { LibSelect } from '../../../shared/components/LibSelect/LibSelect'
import { LibText } from '../../../shared/components/LibText/LibText'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'

export function RoleModal({ onClose }: { onClose: () => void }) {
  const [roleId, setRoleId] = useState('new')
  const [code, setCode] = useState('')
  const [name, setName] = useState('')
  const [permissions, setPermissions] = useState<string[]>([])
  const client = useQueryClient(); const toast = useToast()
  const catalog = useQuery({ queryKey: ['staff', 'role-permissions'], queryFn: async ({ signal }) => { const { data, error, response } = await api.GET('/api/staff/role-permissions', { signal }); if (!response.ok || !data) throw apiError(error); return data } })
  const save = useMutation({ mutationFn: async () => {
    const headers = { 'X-Requested-With': 'XMLHttpRequest' }
    const result = roleId === 'new' ? await api.POST('/api/staff/roles', { headers, body: { code: code.trim(), name: name.trim(), permissions } }) : await api.PUT('/api/staff/roles/{id}', { headers, params: { path: { id: roleId } }, body: { name: name.trim(), permissions } })
    if (!result.response.ok) throw apiError(result.error)
  }, onSuccess: async () => { await client.invalidateQueries({ queryKey: ['staff'] }); toast('Đã lưu vai trò.', 'success'); setRoleId('new'); setCode(''); setName(''); setPermissions([]) } })
  const choose = (id: string) => { setRoleId(id); const role = catalog.data?.roles.find((item) => item.id === id); setCode(role?.code ?? ''); setName(role?.name ?? ''); setPermissions(role?.permissions ?? []); save.reset() }
  const submit = (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); if (name.trim() && (roleId !== 'new' || code.trim())) save.mutate() }
  return <Modal open title="Vai trò và quyền" onClose={onClose}><form onSubmit={submit} className="mt-5 grid gap-4"><label className="grid gap-2 text-sm">Vai trò<LibSelect value={roleId} onChange={(event) => choose(event.target.value)}><option value="new">+ Vai trò mới</option>{catalog.data?.roles.map((role) => <option key={role.id} value={role.id}>{role.name}</option>)}</LibSelect></label><label className="grid gap-2 text-sm">Mã vai trò<LibInput required maxLength={50} disabled={roleId !== 'new'} value={code} onChange={(event) => setCode(event.target.value)}/></label><label className="grid gap-2 text-sm">Tên vai trò<LibInput required maxLength={100} value={name} onChange={(event) => setName(event.target.value)}/></label><fieldset className="grid gap-2"><legend className="mb-2 text-sm">Quyền được cấp</legend>{catalog.isPending ? <LibText className="text-xs">Đang tải...</LibText> : catalog.error ? <LibText role="alert" className="text-xs text-red-600">Không thể tải danh sách quyền.</LibText> : catalog.data.permissions.map((permission) => <label key={permission.id} className="flex min-h-9 items-center gap-2 text-sm"><LibChoice type="checkbox" checked={permissions.includes(permission.code)} onChange={(event) => setPermissions((current) => event.target.checked ? [...current, permission.code] : current.filter((value) => value !== permission.code))}/>{permission.name}</label>)}</fieldset>{save.error && <LibText role="alert" className="text-xs text-red-600">{save.error.message}</LibText>}<LibButton type="submit" disabled={save.isPending || catalog.isPending || !!catalog.error} className="min-h-11 rounded-lg bg-[#6d67d4] text-sm font-semibold text-white disabled:opacity-50">{save.isPending ? 'Đang lưu...' : 'Lưu vai trò'}</LibButton></form></Modal>
}
