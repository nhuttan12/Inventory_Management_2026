import type { ComponentPropsWithoutRef } from 'react'

type LibChoiceProps = Omit<ComponentPropsWithoutRef<'input'>, 'type'> & { type: 'radio' | 'checkbox' }
export function LibChoice(props: LibChoiceProps) {
  return <input {...props} className={`size-4 shrink-0 accent-[#6d67d4] ${props.className ?? ''}`}/>
}
