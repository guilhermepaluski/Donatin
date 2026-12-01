import type { ReactNode } from 'react'
import type { LucideIcon } from 'lucide-react'
import { categoryLabel } from '../lib/campaignsEnums'
import type { CampaignCategory } from '../types'

interface Props {
  label: string // nome acessível, ex.: "Resumo da campanha"
  imageUrl: string | null
  fallbackIcon: LucideIcon // ícone quando não há imagem
  category: CampaignCategory
  title: string
  owner: string | null
  children: ReactNode // progresso (campanha) ou quantidade disponível (anúncio)
  items: { icon: LucideIcon; text: string }[]
}

// resumo ao lado do formulário (no celular aparece antes dele) — usado ao doar e ao pedir um item
export function SummaryAside({ label, imageUrl, fallbackIcon: Fallback, category, title, owner, children, items }: Props) {
  return (
    <aside aria-label={label} className="order-first space-y-4 rounded-3xl border border-neutral-200 bg-white p-5 lg:sticky lg:top-24 lg:order-last">
      <div className="relative aspect-4/3 overflow-hidden rounded-2xl bg-neutral-100">
        {imageUrl ? (
          <img src={imageUrl} alt="" className="absolute inset-0 size-full object-cover" />
        ) : (
          <div className="grid size-full place-items-center text-primary/40">
            <Fallback size={56} aria-hidden />
          </div>
        )}
      </div>
      <span className="inline-block rounded-full bg-primary px-3 py-1 text-xs font-bold tracking-wide text-white">
        {categoryLabel(category)}
      </span>
      <h2 className="text-lg capitalize font-bold leading-snug text-dark">{title}</h2>
      {owner && <p className="text-sm text-neutral-600">{owner}</p>}
      <div>{children}</div>
      <ul className="space-y-2 text-sm text-neutral-600">
        {items.map(({ icon: Icon, text }) => (
          <li key={text} className="flex items-center gap-2"><Icon size={16} aria-hidden className="text-primary" /> {text}</li>
        ))}
      </ul>
    </aside>
  )
}
