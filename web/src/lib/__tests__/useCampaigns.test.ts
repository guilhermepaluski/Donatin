import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { act, renderHook, waitFor } from '@testing-library/react'
import { useCampaignDetails, useCampaigns, useClosestToGoalCampaigns, useDebounced } from '../useCampaigns'
import { api } from '../api'
import { makeCampaign, makePage } from '../../test/factories'

vi.mock('../api', async orig => ({ ...(await orig<typeof import('../api')>()), api: vi.fn() }))
const apiMock = vi.mocked(api)

describe('useCampaigns e amigos', () => {
  beforeEach(() => {
    apiMock.mockReset()
    apiMock.mockResolvedValue(makePage([]))
  })

  it.each([
    ['', '', '/campaigns'],
    ['Roupas', '', '/campaigns?category=Roupas'],
    ['', 'casaco azul', '/campaigns?keyword=casaco+azul'],
    ['Roupas', 'casaco', '/campaigns?category=Roupas&keyword=casaco'],
  ])('categoria "%s" + busca "%s" chama %s', (category, keyword, url) => {
    renderHook(() => useCampaigns(category, keyword))

    expect(apiMock).toHaveBeenCalledWith(url)
  })

  it('a página só entra na URL a partir da 2', () => {
    renderHook(() => useCampaigns('Roupas', '', 2))

    expect(apiMock).toHaveBeenCalledWith('/campaigns?category=Roupas&page=2')
  })

  it('useCampaigns devolve os itens e o total da página', async () => {
    apiMock.mockResolvedValue(makePage([makeCampaign()], { totalCount: 31, totalPages: 2 }))
    const { result } = renderHook(() => useCampaigns('', ''))

    await waitFor(() => expect(result.current.campaigns).toHaveLength(1))
    expect(result.current.totalCount).toBe(31)
    expect(result.current.totalPages).toBe(2)
  })

  it('useCampaigns devolve lista vazia enquanto não há dados', () => {
    const { result } = renderHook(() => useCampaigns('', ''))

    expect(result.current.campaigns).toEqual([])
  })

  it('useCampaignDetails busca a campanha pelo id', () => {
    renderHook(() => useCampaignDetails('camp-1'))

    expect(apiMock).toHaveBeenCalledWith('/campaigns/camp-1')
  })

  it('useClosestToGoalCampaigns pede o limite informado', () => {
    renderHook(() => useClosestToGoalCampaigns(5))

    expect(apiMock).toHaveBeenCalledWith('/campaigns/closest-to-goal?limit=5')
  })
})

describe('useDebounced', () => {
  beforeEach(() => vi.useFakeTimers())
  afterEach(() => vi.useRealTimers())

  it('só entrega o valor novo depois que a pessoa para de digitar', () => {
    const { result, rerender } = renderHook(({ v }) => useDebounced(v, 300), { initialProps: { v: 'a' } })

    rerender({ v: 'ab' })
    act(() => vi.advanceTimersByTime(200))
    rerender({ v: 'abc' }) // digitou de novo antes dos 300ms: reinicia a contagem
    act(() => vi.advanceTimersByTime(200))
    expect(result.current).toBe('a')

    act(() => vi.advanceTimersByTime(100))
    expect(result.current).toBe('abc')
  })
})
