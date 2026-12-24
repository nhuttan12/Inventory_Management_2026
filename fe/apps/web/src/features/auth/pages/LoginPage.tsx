import { LoginForm } from '../components/LoginForm'
import { Icon } from '../../../shared/components/Icon/Icon'
import { LibText } from '../../../shared/components/LibText/LibText'

export function LoginPage() {
  return <main className="flex min-h-dvh items-center justify-center bg-[#f8f9fc] px-4 py-10">
    <section className="w-full max-w-md rounded-2xl border border-[#e9eaf0] bg-white p-6 shadow-[0_16px_50px_rgba(39,37,83,0.06)] sm:p-9" aria-labelledby="login-heading">
      <div className="mb-8 flex items-center gap-3">
        <LibText className="grid size-11 place-items-center rounded-xl bg-[#6d67d4] text-white"><Icon name="box" size={22}/></LibText>
        <div><LibText as="strong" className="block text-lg tracking-tight text-[#242535]">stockwise</LibText><LibText as="small" className="text-xs text-[#999aa7]">Quản lý quán cà phê</LibText></div>
      </div>
      <LibText as="h1" id="login-heading" className="text-2xl font-bold tracking-tight text-[#242535]">Đăng nhập</LibText>
      <LoginForm/>
    </section>
  </main>
}
