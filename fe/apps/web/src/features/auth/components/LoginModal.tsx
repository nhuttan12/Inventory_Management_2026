import { Modal } from '../../../shared/components/Modal/Modal'
import { LoginForm } from './LoginForm'

export function LoginModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  return <Modal open={open} title="Đăng nhập" onClose={onClose}><LoginForm onSuccess={onClose}/></Modal>
}
