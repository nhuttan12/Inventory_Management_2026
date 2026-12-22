import type { ComponentPropsWithoutRef } from 'react'
import { Icon } from '../Icon/Icon'
import { LibText } from '../LibText/LibText'

type LibInputProps = Omit<ComponentPropsWithoutRef<'input'>, 'type'> & {
  type?: 'text' | 'search' | 'password' | 'number' | 'date' | 'file'
  wrapperClassName?: string
}

export function LibInput({ type = 'text', className = '', wrapperClassName = '', ...props }: LibInputProps) {
  return <div className={`relative min-w-0 ${wrapperClassName}`}>
    {type === 'search' && <LibText aria-hidden="true" className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-[#a0a2b0]"><Icon name="search" size={16}/></LibText>}
    <input {...props} type={type} className={`h-10 min-w-0 w-full rounded-lg border border-[#e9eaf0] bg-[#fafafd] pr-3 text-xs text-[#343544] placeholder:text-[#aaaab7] ${type === 'search' ? 'pl-9' : 'pl-3'} ${className}`}/>
  </div>
}
