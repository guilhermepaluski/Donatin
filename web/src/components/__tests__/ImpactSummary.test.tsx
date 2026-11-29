import { beforeEach, describe, expect, it, vi } from 'vitest'
import { render, screen, within } from '@testing-library/react'
import { ImpactSummary } from '../ImpactSummary'
import { api, ApiError } from '../../lib/api'
import { routeApi } from '../../test/apiMock'
import type { MyImpact } from '../../types'

vi.mock('../../lib/api', async orig => ({ ...(await orig<typeof import('../../lib/api')>()), api: vi.fn() }))
const apiMock = vi.mocked(api)

const impact = (over: Partial<MyImpact> = {}): MyImpact => ({
  itemsDonated: 12,
  completedDonations: 4,
  campaignsHelped: 3,
  byCategory: [{ category: 'Roupas', items: 8 }, { category: 'Educacao', items: 4 }],
  itemsReceived: 0,
  ...over,
})

const renderWith = (reply: MyImpact | ApiError) => {
  routeApi(apiMock, { 'GET /impact/mine': reply })
  render(<ImpactSummary />)
}

describe('ImpactSummary (RF27)', () => {
  beforeEach(() => { apiMock.mockReset() })

  it('mostra itens doados, doações concluídas e campanhas ajudadas', async () => {
    renderWith(impact())

    const panel = within(await screen.findByRole('region', { name: 'Seu impacto' }))
    expect(panel.getByText('12')).toBeInTheDocument()
    expect(panel.getByText('itens doados')).toBeInTheDocument()
    expect(panel.getByText('4')).toBeInTheDocument()
    expect(panel.getByText('doações concluídas')).toBeInTheDocument()
    expect(panel.getByText('3')).toBeInTheDocument()
    expect(panel.getByText('campanhas ajudadas')).toBeInTheDocument()
  })

  it('mostra os itens por categoria com o nome legível', async () => {
    renderWith(impact())

    const list = within(await screen.findByRole('list', { name: 'Itens por categoria' }))
    expect(list.getByText('Roupas: 8 itens')).toBeInTheDocument()
    expect(list.getByText('Educação: 4 itens')).toBeInTheDocument()
  })

  it('usa o singular quando é um só', async () => {
    renderWith(impact({ itemsDonated: 1, completedDonations: 1, campaignsHelped: 1, byCategory: [{ category: 'Higiene', items: 1 }] }))

    expect(await screen.findByText('item doado')).toBeInTheDocument()
    expect(screen.getByText('doação concluída')).toBeInTheDocument()
    expect(screen.getByText('campanha ajudada')).toBeInTheDocument()
    expect(screen.getByText('Higiene: 1 item')).toBeInTheDocument()
  })

  it('quem é receptor vê também os itens recebidos nas suas campanhas', async () => {
    renderWith(impact({ itemsReceived: 20 }))

    expect(await screen.findByText('itens recebidos nas suas campanhas')).toBeInTheDocument()
    expect(screen.getByText('20')).toBeInTheDocument()
  })

  it('sem itens recebidos não mostra esse número', async () => {
    renderWith(impact({ itemsReceived: 0 }))

    await screen.findByRole('region', { name: 'Seu impacto' })
    expect(screen.queryByText('itens recebidos nas suas campanhas')).toBeNull()
  })

  it('sem nenhuma doação concluída explica quando o impacto aparece', async () => {
    renderWith(impact({ itemsDonated: 0, completedDonations: 0, campaignsHelped: 0, byCategory: [] }))

    expect(await screen.findByText('Seu impacto aparece aqui quando o dono da campanha confirmar que recebeu uma doação sua.')).toBeInTheDocument()
    expect(screen.queryByRole('list', { name: 'Itens por categoria' })).toBeNull()
  })

  it('erro ao carregar não mostra o painel (o resto da página continua funcionando)', async () => {
    renderWith(new ApiError(500, 'Falhou.'))

    await vi.waitFor(() => expect(apiMock).toHaveBeenCalled())
    expect(screen.queryByRole('region', { name: 'Seu impacto' })).toBeNull()
  })
})
