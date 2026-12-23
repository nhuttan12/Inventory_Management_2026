import { useState, type FormEvent } from 'react'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import { LibText } from '../../../shared/components/LibText/LibText'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'
import { useLogin } from '../queries/useSession'

export function LoginForm({ onSuccess }: { onSuccess?: () => void }) {
  const [showPassword, setShowPassword] = useState(false)
  const [userName, setUserName] = useState('')
  const [password, setPassword] = useState('')
  const showToast = useToast()
  const login = useLogin()
  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    try {
      await login.mutateAsync({ userName: userName.trim(), password })
      setPassword('')
      onSuccess?.()
      showToast('Đăng nhập thành công.', 'success')
    } catch { /* Lỗi được hiển thị trong biểu mẫu. */ }
  }
  return <>
    <LibText as="p" className="mt-2 text-sm leading-relaxed text-[#858797]">Chào mừng bạn trở lại. Đăng nhập để tiếp tục quản lý quán.</LibText>
    <form className="mt-6 grid gap-2" onSubmit={(event) => void submit(event)}>
      <label className="mt-1.5 text-xs font-semibold text-[#515360]" htmlFor="login-username">Tên đăng nhập</label>
      <LibInput className="h-[43px] text-[13px]" id="login-username" name="username" autoComplete="username" placeholder="Nhập tên đăng nhập" required maxLength={100} value={userName} onChange={(event) => setUserName(event.target.value)}/>
      <label className="mt-1.5 text-xs font-semibold text-[#515360]" htmlFor="login-password">Mật khẩu</label>
      <div className="flex items-center rounded-lg border border-[#e7e8ee] focus-within:outline-3 focus-within:outline-offset-2 focus-within:outline-[#b6b2f5]"><LibInput wrapperClassName="min-w-0 flex-1" className="!h-[43px] !border-0 !bg-transparent px-3 text-[13px] outline-none placeholder:text-[#b1b2bd]" id="login-password" name="password" type={showPassword ? 'text' : 'password'} autoComplete="current-password" placeholder="Nhập mật khẩu" required maxLength={1024} value={password} onChange={(event) => setPassword(event.target.value)}/><LibButton className="px-3 py-2.5 text-[11px] font-semibold text-[#746ed0]" onClick={() => setShowPassword(!showPassword)} aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}>{showPassword ? 'Ẩn' : 'Hiện'}</LibButton></div>
      {login.error && <LibText as="p" role="alert" className="mt-2 text-xs text-red-600">{login.error.message}</LibText>}
      <LibButton disabled={login.isPending} className="mt-4 flex h-11 items-center justify-center gap-2.5 rounded-lg bg-[#6d67d4] text-[13px] font-bold text-white hover:bg-[#5f59c5] disabled:opacity-50" type="submit">{login.isPending ? 'Đang đăng nhập...' : 'Đăng nhập'} <LibText aria-hidden="true">→</LibText></LibButton>
    </form>
    <LibText as="p" className="mt-5 text-center text-xs text-[#999aa7]">Chưa có tài khoản? Vui lòng liên hệ quản trị viên.</LibText>
  </>
}
