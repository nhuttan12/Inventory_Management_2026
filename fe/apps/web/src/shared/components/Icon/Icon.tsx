import type { ReactNode } from 'react'

export type IconName = 'grid' | 'box' | 'warehouse' | 'file' | 'sparkle' | 'settings' | 'search' | 'bell' | 'arrow' | 'plus' | 'clip' | 'chevron' | 'clock' | 'trend' | 'menu' | 'coffee' | 'receipt' | 'users' | 'chart'
const paths: Record<IconName, ReactNode> = {
  grid: <><rect x="3" y="3" width="7" height="7" rx="1.5"/><rect x="14" y="3" width="7" height="7" rx="1.5"/><rect x="3" y="14" width="7" height="7" rx="1.5"/><rect x="14" y="14" width="7" height="7" rx="1.5"/></>,
  box: <><path d="m12 3 8 4.5v9L12 21l-8-4.5v-9L12 3Z"/><path d="m4 7.5 8 4.5 8-4.5M12 12v9"/></>,
  warehouse: <><path d="M3 10 12 4l9 6v10H3V10Z"/><path d="M7 20v-7h10v7M7 10h10"/></>,
  file: <><path d="M6 3h8l4 4v14H6V3Z"/><path d="M14 3v5h4M9 12h6M9 16h6"/></>,
  sparkle: <path d="m12 2 1.7 5.3L19 9l-5.3 1.7L12 16l-1.7-5.3L5 9l5.3-1.7L12 2ZM19 14l.8 2.2L22 17l-2.2.8L19 20l-.8-2.2L16 17l2.2-.8L19 14Z"/>,
  settings: <><circle cx="12" cy="12" r="3"/><path d="M19 12a7 7 0 0 0-.1-1l1.5-1.2-1.5-2.6-1.9.7-1.7-1L15 5H9l-.3 1.9-1.7 1-1.9-.7-1.5 2.6L5.1 11v2l-1.5 1.2 1.5 2.6 1.9-.7 1.7 1L9 19h6l.3-1.9 1.7-1 1.9.7 1.5-2.6-1.5-1.2Z"/></>,
  search: <><circle cx="10.5" cy="10.5" r="6.5"/><path d="m16 16 4 4"/></>, bell: <><path d="M18 8a6 6 0 0 0-12 0c0 7-2 7-2 9h16c0-2-2-2-2-9ZM10 20h4"/></>,
  arrow: <path d="M5 12h14M14 7l5 5-5 5"/>, plus: <path d="M12 5v14M5 12h14"/>, clip: <path d="m8 12 6-6a3 3 0 0 1 4 4l-8 8a5 5 0 0 1-7-7l8-8"/>, chevron: <path d="m9 18 6-6-6-6"/>, clock: <><circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/></>, trend: <path d="m4 16 5-5 4 3 7-7M15 7h5v5"/>, menu: <path d="M4 7h16M4 12h16M4 17h16"/>,
  coffee: <><path d="M4 8h13v6a5 5 0 0 1-5 5H9a5 5 0 0 1-5-5V8ZM17 10h2a2.5 2.5 0 0 1 0 5h-2M7 3v2M11 3v2M15 3v2M4 21h14"/></>,
  receipt: <><path d="M5 3h14v18l-3-1.5-3 1.5-3-1.5L7 21l-2-1V3Z"/><path d="M8 8h8M8 12h8M8 16h4"/></>,
  users: <><circle cx="9" cy="8" r="3"/><path d="M3 20v-2a6 6 0 0 1 12 0v2M16 5a3 3 0 0 1 0 6M17 14a5 5 0 0 1 4 5v1"/></>,
  chart: <><path d="M4 20h16M7 17v-6M12 17V5M17 17v-9"/></>,
}
export function Icon({ name, size = 18 }: { name: IconName; size?: number }) { return <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">{paths[name]}</svg> }
