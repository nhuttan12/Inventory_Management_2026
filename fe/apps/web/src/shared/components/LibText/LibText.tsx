import { createElement, type ComponentPropsWithoutRef } from 'react'

type TextTag = 'p' | 'span' | 'h1' | 'h2' | 'h3' | 'h4' | 'small' | 'strong'
type Props = ComponentPropsWithoutRef<'span'> & { as?: TextTag }

export function LibText({ as = 'span', ...props }: Props) {
  return createElement(as, props)
}
