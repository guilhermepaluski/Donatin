import { useEffect, useState } from "react";
import { useFetch } from './useFetch'
import type { Campaign, Page } from "../types";

// monta a query só com os filtros preenchidos: ?category=...&keyword=...&page=... (campanhas e anúncios)
export function filtersQuery(category: string, keyword: string, page = 1) {
  const params = new URLSearchParams()

  if (category)
    params.set('category', category)
  if (keyword)
    params.set('keyword', keyword)
  if (page > 1)
    params.set('page', String(page))

  const query = params.toString()
  return query ? `?${query}` : ''
}

// URL = GET /campaigns?category=...&keyword=...&page=...
export function useCampaigns(category: string, keyword: string, page = 1) {
  const { data, ...rest } = useFetch<Page<Campaign>>(`/campaigns${filtersQuery(category, keyword, page)}`)
  return { campaigns: data?.items ?? [], totalCount: data?.totalCount ?? 0, totalPages: data?.totalPages ?? 0, ...rest }
}

// GET /campaigns/${id}
export function useCampaignDetails(id: string) {
  const { data, ...rest } = useFetch<Campaign>(`/campaigns/${id}`)
  return { campaign: data, ...rest } // return just one campaign here
}

// GET /campaigns/closest-to-goal?limit=3
export function useClosestToGoalCampaigns(limit = 3) {
  const { data, ...rest } = useFetch<Campaign[]>(`/campaigns/closest-to-goal?limit=${limit}`)
  return { campaigns: data ?? [], ...rest }
}

// espera o usuário parar de digitar antes de buscar (evita uma requisição por letra)
export function useDebounced<T>(value: T, ms: number) {
  const [debounced, setDebounced] = useState(value)
  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), ms)
    return () => clearTimeout(timer)
  }, [value, ms])
  return debounced
}