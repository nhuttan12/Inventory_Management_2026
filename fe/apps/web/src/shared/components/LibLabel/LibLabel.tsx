import type { ReactNode } from 'react'
import { LibText } from '../LibText/LibText'

export type LibLabelType = 'completed' | 'inProgress' | 'error' | 'neutral'

const colorByType: Record<LibLabelType, string> = {
  completed: 'bg-emerald-50 text-emerald-700',
  inProgress: 'bg-amber-50 text-amber-700',
  error: 'bg-red-50 text-red-700',
  neutral: 'bg-slate-100 text-slate-600',
}

type LibLabelProps = { type: LibLabelType; children: ReactNode; className?: string }

export function LibLabel({ type, children, className = '' }: LibLabelProps) {
  return <LibText className={`inline-flex items-center whitespace-nowrap rounded px-1.5 py-1 text-[10px] font-medium leading-none ${colorByType[type]} ${className}`}>{children}</LibText>
}
