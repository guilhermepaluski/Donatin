import { useSearchParams } from 'react-router-dom'

// busca por texto + filtro de categoria, guardados na URL (?category=Roupas&keyword=casaco)
// usado na lista de campanhas e na de anúncios
export function useSearchFilters() {
  const [params, setParams] = useSearchParams()
  const category = params.get('category') ?? ''
  const keyword = params.get('keyword') ?? ''

  function setParam(key: 'category' | 'keyword', value: string) {
    const urlSearch = new URLSearchParams(params)
    if (value) urlSearch.set(key, value)
    else urlSearch.delete(key)

    setParams(urlSearch, { replace: true })
  }

  return { category, keyword, setParam }
}
