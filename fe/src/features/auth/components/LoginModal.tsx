import { useState, type FormEvent } from 'react'
import { Modal } from '../../../shared/components/Modal/Modal'
import { useToast } from '../../../shared/components/Toast/ToastContext'
import { LibText } from '../../../shared/components/LibText/LibText'
import { LibButton } from '../../../shared/components/LibButton/LibButton'
import { LibInput } from '../../../shared/components/LibInput/LibInput'

export function LoginModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const [showPassword, setShowPassword] = useState(false)
  const showToast = useToast()
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    onClose()
    showToast('Chức năng đăng nhập đang được phát triển. Tài khoản chưa được xác thực.')
  }
  return <Modal open={open} title="Đăng nhập" onClose={onClose}>
    <LibText as="p" className="mt-2 text-[13px] leading-relaxed text-[#858797]">Chào mừng bạn trở lại Stockwise. Đăng nhập để tiếp tục quản lý kho.</LibText>
    <form className="mt-5 grid gap-2" onSubmit={submit}>
      <label className="mt-1.5 text-xs font-semibold text-[#515360]" htmlFor="login-username">Tên đăng nhập</label>
      <LibInput className="h-[43px] text-[13px]" id="login-username" name="username" autoComplete="username" placeholder="Nhập tên đăng nhập" required maxLength={100}/>
      <label className="mt-1.5 text-xs font-semibold text-[#515360]" htmlFor="login-password">Mật khẩu</label>
      <div className="flex items-center rounded-lg border border-[#e7e8ee] focus-within:outline-3 focus-within:outline-offset-2 focus-within:outline-[#b6b2f5]"><input className="h-[43px] w-full border-0 px-3 text-[13px] outline-none placeholder:text-[#b1b2bd]" id="login-password" name="password" type={showPassword ? 'text' : 'password'} autoComplete="current-password" placeholder="Nhập mật khẩu" required/><LibButton className="px-3 py-2.5 text-[11px] font-semibold text-[#746ed0]" onClick={() => setShowPassword(!showPassword)} aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}>{showPassword ? 'Ẩn' : 'Hiện'}</LibButton></div>
      <LibButton className="mt-4 flex h-11 items-center justify-center gap-2.5 rounded-lg bg-[#6d67d4] text-[13px] font-bold text-white hover:bg-[#5f59c5]" type="submit">Đăng nhập <LibText aria-hidden="true">→</LibText></LibButton>
    </form>
    <LibText as="p" className="mt-5 text-center text-[11px] text-[#999aa7]">Chưa có tài khoản? Vui lòng liên hệ quản trị viên.</LibText>
  </Modal>
}
