import type { ComponentPropsWithoutRef } from 'react'

export function LibButton({ type = 'button', ...props }: ComponentPropsWithoutRef<'button'>) {
  return <button type={type} {...props} />
}
