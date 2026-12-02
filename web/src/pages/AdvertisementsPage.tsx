import { Link } from 'react-router-dom'
import { PlusCircleIcon } from 'lucide-react'
import { AdvertisementCard } from '../components/AdvertisementCard'
import { Pagination } from '../components/Pagination'
import { SearchFilters } from '../components/SearchFilters'
import { useSearchFilters } from '../lib/useSearchFilters'
import { filtersQuery, useDebounced } from '../lib/useCampaigns'
import { useFetch } from '../lib/useFetch'
import type { Advertisement, Page } from '../types'

const grid = 'grid gap-6 sm:grid-cols-2 lg:grid-cols-3'

// GET /advertisements: itens que as pessoas estão oferecendo (só ativos e com item disponível)
export default function AdvertisementsPage() {
  const { category, keyword, page, setParam, setPage } = useSearchFilters()
  const debouncedKeyword = useDebounced(keyword, 300)
  const { data, loading, error, reload } = useFetch<Page<Advertisement>>(`/advertisements${filtersQuery(category, debouncedKeyword, page)}`)
  const advertisements = data?.items ?? []
  const totalCount = data?.totalCount ?? 0

  function renderList() {
    if (error)
      return (
        <div role="alert" className="rounded-2xl border border-red-200 bg-red-50 p-8 text-center text-red-700">
          <p>{error}</p>
          <button type="button" onClick={reload} className="mt-3 cursor-pointer font-bold underline">Tentar novamente</button>
        </div>
      )

    if (loading && advertisements.length === 0)
      return (
        <div role="status" aria-label="Carregando anúncios..." className={grid}>
          {[0, 1, 2].map(i => <div key={i} className="h-72 animate-pulse rounded-2xl bg-neutral-200" />)}
        </div>
      )

    if (advertisements.length === 0)
      return (
        <div className="rounded-2xl border border-dashed border-neutral-300 bg-white p-10 text-center text-neutral-600">
          Nenhum item disponível. Tente outra palavra ou categoria.
        </div>
      )

    return (
      <div className={`${grid} transition-opacity ${loading ? 'opacity-60' : ''}`}>
        {advertisements.map(a => <AdvertisementCard key={a.id} advertisement={a} />)}
      </div>
    )
  }

  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header>
        <h1 className="text-3xl font-extrabold text-dark">Anúncios</h1>
        <p className="mt-1 text-neutral-600">Itens que as pessoas estão doando. Peça o que você precisa.</p>
      </header>

      <SearchFilters label="Buscar anúncios" category={category} keyword={keyword} setParam={setParam} />

      <div className="flex w-full items-center justify-between">
        <p aria-live="polite" className="text-sm text-neutral-600">
          {!loading && !error && `${totalCount} ${totalCount === 1 ? 'anúncio encontrado' : 'anúncios encontrados'}`}
        </p>

        <Link to="/create-advertisement" className="flex h-14 w-50 items-center justify-center gap-2 rounded-2xl bg-primary text-white">
          <PlusCircleIcon className="h-5 w-5" aria-hidden />
          <span>Novo anúncio</span>
        </Link>
      </div>

      {renderList()}

      {!error && <Pagination page={page} totalPages={data?.totalPages ?? 0} onChange={setPage} />}
    </div>
  )
}
