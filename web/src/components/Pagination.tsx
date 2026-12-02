import { ChevronLeft, ChevronRight } from 'lucide-react'

interface Props {
  page: number
  totalPages: number
  onChange: (page: number) => void
}

function pageNumbers(page: number, totalPages: number) {
  const pages: (number | '...')[] = []
  for (let n = 1; n <= totalPages; n++) {
    if (n === 1 || n === totalPages || Math.abs(n - page) <= 1) pages.push(n)
    else if (pages.at(-1) !== '...') pages.push('...')
  }
  return pages
}

const button = 'grid size-10 cursor-pointer place-items-center rounded-full border text-sm font-medium transition'
const idle = 'border-neutral-300 bg-white text-neutral-700 hover:border-primary disabled:cursor-not-allowed disabled:opacity-40 disabled:hover:border-neutral-300'
const current = 'border-primary bg-primary text-white'

export function Pagination({ page, totalPages, onChange }: Props) {
  if (totalPages <= 1 && page <= 1)
    return null

  return (
    <nav aria-label="Paginação" className="flex flex-wrap items-center justify-center gap-2">
      <button type="button" aria-label="Página anterior" disabled={page <= 1} onClick={() => onChange(Math.min(page - 1, Math.max(totalPages, 1)))} className={`${button} ${idle}`}>
        <ChevronLeft size={18} aria-hidden />
      </button>

      {pageNumbers(page, totalPages).map((n, i) =>
        n === '...'
          ? <span key={`gap-${i}`} aria-hidden className="px-1 text-neutral-500">...</span>
          : (
            <button
              key={n}
              type="button"
              aria-label={`Página ${n}`}
              aria-current={n === page ? 'page' : undefined}
              onClick={() => onChange(n)}
              className={`${button} ${n === page ? current : idle}`}
            >
              {n}
            </button>
          ))}

      <button type="button" aria-label="Próxima página" disabled={page >= totalPages} onClick={() => onChange(page + 1)} className={`${button} ${idle}`}>
        <ChevronRight size={18} aria-hidden />
      </button>
    </nav>
  )
}
