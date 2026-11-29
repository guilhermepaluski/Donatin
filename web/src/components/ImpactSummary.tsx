import { HandHeart, Inbox, Megaphone, Package } from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { useFetch } from '../lib/useFetch'
import { categoryLabel } from '../lib/campaignsEnums'
import type { MyImpact } from '../types'

const plural = (n: number, one: string, many: string) => (n === 1 ? one : many)
const formatNumber = (n: number) => n.toLocaleString('pt-BR')

function Stat({ icon: Icon, value, label }: { icon: LucideIcon; value: number; label: string }) {
  return (
    <div className="flex items-center gap-3 rounded-2xl bg-primary/10 p-4">
      <Icon size={28} aria-hidden className="shrink-0 text-primary" />
      <p>
        <b className="block text-2xl font-extrabold text-dark">{formatNumber(value)}</b>
        <span className="text-sm text-neutral-600">{label}</span>
      </p>
    </div>
  )
}

// painel "Seu impacto" da página Doações (RF27): só contam as doações que o dono da campanha confirmou
export function ImpactSummary() {
  const { data } = useFetch<MyImpact>('/impact/mine')

  // carregando ou com erro: não mostra o painel, para não atrapalhar a lista de doações logo abaixo
  if (!data)
    return null

  const d = data
  const nothingYet = d.completedDonations === 0

  return (
    <section aria-labelledby="impact-title" className="space-y-4 rounded-3xl border border-neutral-200 bg-white p-6">
      <h2 id="impact-title" className="text-lg font-bold text-dark">Seu impacto</h2>

      <div className="grid gap-3 sm:grid-cols-3">
        <Stat icon={Package} value={d.itemsDonated} label={plural(d.itemsDonated, 'item doado', 'itens doados')} />
        <Stat icon={HandHeart} value={d.completedDonations} label={plural(d.completedDonations, 'doação concluída', 'doações concluídas')} />
        <Stat icon={Megaphone} value={d.campaignsHelped} label={plural(d.campaignsHelped, 'campanha ajudada', 'campanhas ajudadas')} />
      </div>

      {nothingYet ? (
        <p className="text-sm text-neutral-600">
          Seu impacto aparece aqui quando o dono da campanha confirmar que recebeu uma doação sua.
        </p>
      ) : (
        <ul aria-label="Itens por categoria" className="flex flex-wrap gap-2">
          {d.byCategory.map(c => (
            <li key={c.category} className="rounded-full bg-neutral-100 px-3 py-1 text-sm font-medium text-neutral-700">
              {categoryLabel(c.category)}: {formatNumber(c.items)} {plural(c.items, 'item', 'itens')}
            </li>
          ))}
        </ul>
      )}

      {d.itemsReceived > 0 && (
        <div className="flex items-center gap-3 border-t border-neutral-100 pt-4">
          <Inbox size={24} aria-hidden className="shrink-0 text-primary" />
          <p className="text-neutral-700">
            <b className="mr-1 text-xl font-extrabold text-dark">{formatNumber(d.itemsReceived)}</b>
            <span>{plural(d.itemsReceived, 'item recebido nas suas campanhas', 'itens recebidos nas suas campanhas')}</span>
          </p>
        </div>
      )}
    </section>
  )
}
