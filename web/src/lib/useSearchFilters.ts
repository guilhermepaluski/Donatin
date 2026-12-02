import { useSearchParams } from 'react-router-dom'

// busca por texto + filtro de categoria + página, guardados na URL (?category=Roupas&keyword=casaco&page=2)
// usado na lista de campanhas e na de anúncios
export function useSearchFilters() {
  const [params, setParams] = useSearchParams()
  const category = params.get('category') ?? ''
  const keyword = params.get('keyword') ?? ''
  const page = Math.max(Math.floor(Number(params.get('page'))) || 1, 1)

  function setParam(key: 'category' | 'keyword', value: string) {
    const urlSearch = new URLSearchParams(params)
    if (value) urlSearch.set(key, value)
    else urlSearch.delete(key)
    urlSearch.delete('page')

    setParams(urlSearch, { replace: true })
  }

  function setPage(newPage: number) {
    const urlSearch = new URLSearchParams(params)
    if (newPage > 1) urlSearch.set('page', String(newPage))
    else urlSearch.delete('page')

    setParams(urlSearch)
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  return { category, keyword, page, setParam, setPage }
}
