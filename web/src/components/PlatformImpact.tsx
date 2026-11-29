import { useFetch } from '../lib/useFetch'
import type { PlatformImpact as PlatformImpactData } from '../types'

const plural = (n: number, one: string, many: string) => (n === 1 ? one : many)

// faixa com o impacto da plataforma na Home (RF27): as mesmas métricas do RFC
export function PlatformImpact() {
  const { data } = useFetch<PlatformImpactData>('/impact')

  // carregando ou com erro: some, para não deixar a Home quebrada
  if (!data)
    return null

  const stats = [
    { value: data.itemsDonated, label: plural(data.itemsDonated, 'item doado', 'itens doados') },
    { value: data.completedDonations, label: plural(data.completedDonations, 'doação concluída', 'doações concluídas') },
    { value: data.institutions, label: plural(data.institutions, 'instituição', 'instituições') },
    { value: data.activeCampaigns, label: plural(data.activeCampaigns, 'campanha ativa', 'campanhas ativas') },
  ]

  return (
    <section aria-labelledby="platform-impact-title" className="rounded-3xl bg-primary/10 px-6 py-8">
      <h2 id="platform-impact-title" className="sr-only">Impacto do Donatin</h2>
      <ul className="grid grid-cols-2 gap-6 text-center lg:grid-cols-4">
        {stats.map(s => (
          <li key={s.label}>
            <b className="block text-3xl font-extrabold text-dark sm:text-4xl">{s.value.toLocaleString('pt-BR')}</b>
            <span className="text-sm text-neutral-600">{s.label}</span>
          </li>
        ))}
      </ul>
    </section>
  )
}
