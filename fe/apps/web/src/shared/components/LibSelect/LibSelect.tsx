import type { ComponentPropsWithoutRef } from 'react'

export function LibSelect({ className = '', ...props }: ComponentPropsWithoutRef<'select'>) {
  return <select {...props} className={`min-h-10 min-w-0 w-full rounded-lg border border-[#e9eaf0] bg-white px-3 text-xs text-[#343544] ${className}`}/>
}
