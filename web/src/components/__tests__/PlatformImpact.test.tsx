import { beforeEach, describe, expect, it, vi } from 'vitest'
import { render, screen, within } from '@testing-library/react'
import { PlatformImpact } from '../PlatformImpact'
import { api, ApiError } from '../../lib/api'
import { routeApi } from '../../test/apiMock'
import type { PlatformImpact as PlatformImpactData } from '../../types'

vi.mock('../../lib/api', async orig => ({ ...(await orig<typeof import('../../lib/api')>()), api: vi.fn() }))
const apiMock = vi.mocked(api)

const renderWith = (reply: PlatformImpactData | ApiError) => {
  routeApi(apiMock, { 'GET /impact': reply })
  render(<PlatformImpact />)
}

describe('PlatformImpact (Home)', () => {
  beforeEach(() => { apiMock.mockReset() })

  it('mostra os números da plataforma', async () => {
    renderWith({ itemsDonated: 1250, completedDonations: 80, institutions: 8, activeCampaigns: 15 })

    const panel = within(await screen.findByRole('region', { name: 'Impacto do Donatin' }))
    expect(panel.getByText('1.250')).toBeInTheDocument() // número no formato brasileiro
    expect(panel.getByText('itens doados')).toBeInTheDocument()
    expect(panel.getByText('80')).toBeInTheDocument()
    expect(panel.getByText('doações concluídas')).toBeInTheDocument()
    expect(panel.getByText('8')).toBeInTheDocument()
    expect(panel.getByText('instituições')).toBeInTheDocument()
    expect(panel.getByText('15')).toBeInTheDocument()
    expect(panel.getByText('campanhas ativas')).toBeInTheDocument()
  })

  it('usa o singular quando é um só', async () => {
    renderWith({ itemsDonated: 1, completedDonations: 1, institutions: 1, activeCampaigns: 1 })

    expect(await screen.findByText('item doado')).toBeInTheDocument()
    expect(screen.getByText('doação concluída')).toBeInTheDocument()
    expect(screen.getByText('instituição')).toBeInTheDocument()
    expect(screen.getByText('campanha ativa')).toBeInTheDocument()
  })

  it('erro ao carregar não mostra a faixa (a Home continua funcionando)', async () => {
    renderWith(new ApiError(500, 'Falhou.'))

    await vi.waitFor(() => expect(apiMock).toHaveBeenCalled())
    expect(screen.queryByRole('region', { name: 'Impacto do Donatin' })).toBeNull()
  })
})
