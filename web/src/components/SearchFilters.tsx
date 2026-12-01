import { Search } from 'lucide-react'
import { CATEGORIES } from '../lib/campaignsEnums'

// busca por texto + filtro de categoria (lista de campanhas e de anúncios); os valores vêm do useSearchFilters
const categorySelected = (active: boolean) =>
  `cursor-pointer rounded-full border px-4 py-2 text-sm font-medium transition ${
    active
      ? 'border-primary bg-primary text-white'
      : 'border-neutral-300 bg-white text-neutral-700 hover:border-primary'
  }`

interface Props {
  label: string // ex.: "Buscar campanhas"
  category: string
  keyword: string
  setParam: (key: 'category' | 'keyword', value: string) => void
}

export function SearchFilters({ label, category, keyword, setParam }: Props) {
  return (
    <>
      {/* searching */}
      <div className="relative">
        <label htmlFor="busca" className="sr-only">
          {label}
        </label>
        <Search
          size={20}
          aria-hidden
          className="pointer-events-none absolute left-4 top-1/2 -translate-y-1/2 text-neutral-500"
        />
        <input
          id="busca"
          type="search"
          value={keyword}
          onChange={(e) => setParam('keyword', e.target.value)}
          placeholder={`${label}...`}
          className="h-12 w-full rounded-full border border-neutral-300 bg-white pl-12 pr-4 outline-none focus:border-primary focus-visible:outline-2 focus-visible:outline-primary"
        />
      </div>

      {/* categories */}
      <div role="group" className="flex flex-wrap gap-3">
        <button
          type="button"
          aria-pressed={!category}
          onClick={() => setParam('category', '')}
          className={categorySelected(!category)}
        >
          Todas
        </button>
        {CATEGORIES.map((c) => (
          <button
            key={c.value}
            type="button"
            aria-pressed={category === c.value}
            onClick={() => setParam('category', c.value)}
            className={categorySelected(category === c.value)}
          >
            {c.label}
          </button>
        ))}
      </div>
    </>
  )
}
