import { LibText } from '../../../shared/components/LibText/LibText'
import drinksImage from '../assets/drinks.png'
import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { LibImage } from '../../../shared/components/LibImage/LibImage'

function ImageContent({ itemId, version, category, className }: { itemId: string; version: number; category: string; className: string }) {
  const [failed, setFailed] = useState(false)
  const name = category.toLocaleLowerCase('vi')
  const position = name.includes('matcha') ? 'center' : name.includes('trà') ? 'right' : 'left'
  return <LibText aria-hidden="true" className={`block shrink-0 overflow-hidden rounded-xl bg-[#f4eee8] bg-no-repeat ${className}`} style={{ backgroundImage: `url(${drinksImage})`, backgroundSize: '300% 100%', backgroundPosition: position }}>{!failed && <LibImage src={`/api/menu/items/${itemId}/image?v=${version}`} alt="" loading="lazy" onError={() => setFailed(true)} className="h-full w-full object-cover"/>}</LibText>
}
export function DrinkImage({ itemId, category, className = '' }: { itemId: string; category: string; className?: string }) {
  const { data: version = 0 } = useQuery({ queryKey: ['menu', 'image-version', itemId], queryFn: () => 0, initialData: 0, staleTime: Infinity })
  return <ImageContent key={`${itemId}-${version}`} itemId={itemId} version={version} category={category} className={className}/>
}
