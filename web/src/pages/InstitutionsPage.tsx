import { Link, useSearchParams } from 'react-router-dom'
import { Building2, ExternalLink, HandHeart, MapPin, Phone, Search } from 'lucide-react'
import { Avatar } from '../components/Avatar'
import { useDebounced } from '../lib/useCampaigns'
import { useFetch } from '../lib/useFetch'
import { mapsUrl } from '../lib/maps'
import { digits } from '../lib/masks'
import type { Institution } from '../types'

const grid = 'grid gap-6 sm:grid-cols-2 lg:grid-cols-3'

const campaignsLabel = (n: number) =>
  n === 0 ? 'Nenhuma campanha ativa no momento' : `${n} ${n === 1 ? 'campanha ativa' : 'campanhas ativas'}`

function InstitutionCard({ institution: { profile: p, activeCampaigns } }: { institution: Institution }) {
  const titleId = `institution-${p.id}`

  return (
    <article aria-labelledby={titleId} className="flex flex-col gap-4 rounded-3xl border border-neutral-200 bg-white p-5">
      <header className="flex items-center gap-3">
        <Avatar name={p.name} photoUrl={p.profilePhotoUrl} className="size-14 text-lg" />
        <div className="min-w-0">
          <h2 id={titleId} className="truncate text-lg font-bold text-dark">
            <Link to={`/users/${p.id}`} className="hover:underline">{p.name}</Link>
          </h2>
          <p className="flex items-center gap-1 text-sm text-neutral-500">
            <MapPin size={14} aria-hidden /> {p.city}/{p.uf}
          </p>
        </div>
      </header>

      {p.aboutMe && <p className="line-clamp-2 text-sm text-neutral-700">{p.aboutMe}</p>}

      <div className="space-y-2 text-sm text-neutral-700">
        {p.address && (
          <div className="flex items-start gap-2">
            <Building2 size={16} aria-hidden className="mt-0.5 shrink-0 text-primary" />
            <div>
              <p>{p.address}</p>
              <a
                href={mapsUrl(p.address)}
                target="_blank"
                rel="noreferrer"
                className="mt-1 inline-flex items-center gap-1 font-bold text-primary hover:underline"
              >
                Ver no mapa <ExternalLink size={14} aria-hidden />
              </a>
            </div>
          </div>
        )}
        {p.phone && (
          <p className="flex items-center gap-2">
            <Phone size={16} aria-hidden className="shrink-0 text-primary" />
            <a href={`tel:${digits(p.phone)}`} className="font-bold text-dark hover:underline">{p.phone}</a>
          </p>
        )}
      </div>

      <footer className="mt-auto flex items-center gap-2 border-t border-neutral-100 pt-4 text-sm font-medium text-neutral-600">
        <HandHeart size={16} aria-hidden className="text-primary" /> {campaignsLabel(activeCampaigns)}
      </footer>
    </article>
  )
}

// /institutions: lista de instituições com localização (RF13)
export default function InstitutionsPage() {
  // a busca fica na URL, como em /campaigns: /institutions?keyword=centro
  const [params, setParams] = useSearchParams()
  const keyword = params.get('keyword') ?? ''

  function setKeyword(value: string) {
    setParams(value ? { keyword: value } : {}, { replace: true })
  }

  const debouncedKeyword = useDebounced(keyword, 300)
  const query = debouncedKeyword ? `?keyword=${encodeURIComponent(debouncedKeyword)}` : ''
  const { data, loading, error, reload } = useFetch<Institution[]>(`/institutions${query}`)
  const institutions = data ?? []

  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header>
        <h1 className="text-3xl font-extrabold text-dark">Instituições</h1>
        <p className="mt-1 text-neutral-600">Conheça as instituições cadastradas e veja onde elas ficam.</p>
      </header>

      <div className="relative">
        <label htmlFor="busca" className="sr-only">Buscar instituições</label>
        <Search size={20} aria-hidden className="pointer-events-none absolute left-4 top-1/2 -translate-y-1/2 text-neutral-500" />
        <input
          id="busca"
          type="search"
          value={keyword}
          onChange={e => setKeyword(e.target.value)}
          placeholder="Buscar por nome, cidade ou bairro..."
          className="h-12 w-full rounded-full border border-neutral-300 bg-white pl-12 pr-4 outline-none focus:border-primary focus-visible:outline-2 focus-visible:outline-primary"
        />
      </div>

      <p aria-live="polite" className="text-sm text-neutral-600">
        {loading
          ? 'Buscando...'
          : error
            ? ''
            : `${institutions.length} ${institutions.length === 1 ? 'instituição encontrada' : 'instituições encontradas'}`}
      </p>

      {error ? (
        <div role="alert" className="rounded-2xl border border-red-200 bg-red-50 p-8 text-center text-red-700">
          <p>{error}</p>
          <button type="button" onClick={reload} className="mt-3 cursor-pointer font-bold underline">
            Tentar novamente
          </button>
        </div>
      ) : loading && institutions.length === 0 ? (
        <div role="status" aria-label="Carregando instituições..." className={grid}>
          {[0, 1, 2].map(i => <div key={i} className="h-56 animate-pulse rounded-3xl bg-neutral-200" />)}
        </div>
      ) : institutions.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-neutral-300 bg-white p-10 text-center text-neutral-600">
          Nenhuma instituição encontrada. Tente outro nome, cidade ou bairro.
        </div>
      ) : (
        <div className={`${grid} transition-opacity ${loading ? 'opacity-60' : ''}`}>
          {institutions.map(i => <InstitutionCard key={i.profile.id} institution={i} />)}
        </div>
      )}
    </div>
  )
}
