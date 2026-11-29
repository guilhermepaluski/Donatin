import { beforeEach, describe, expect, it, vi } from 'vitest'
import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import InstitutionsPage from '../InstitutionsPage'
import { api, ApiError } from '../../lib/api'
import { makePublicProfile } from '../../test/factories'
import type { Institution, PublicProfile } from '../../types'

vi.mock('../../lib/api', async orig => ({ ...(await orig<typeof import('../../lib/api')>()), api: vi.fn() }))
const apiMock = vi.mocked(api)

const institution = (activeCampaigns = 2, profile: Partial<PublicProfile> = {}): Institution =>
  ({ profile: makePublicProfile(profile), activeCampaigns })

const renderPage = (url = '/institutions') => render(<MemoryRouter initialEntries={[url]}><InstitutionsPage /></MemoryRouter>)

describe('InstitutionsPage', () => {
  beforeEach(() => {
    apiMock.mockReset()
    apiMock.mockResolvedValue([
      institution(2),
      institution(0, { id: 'inst-2', name: 'Creche Alegria', address: null, phone: null }),
    ])
  })

  it('mostra quantas instituições encontrou (e o singular)', async () => {
    renderPage()
    expect(await screen.findByText('2 instituições encontradas')).toBeInTheDocument()

    apiMock.mockResolvedValue([institution()])
    renderPage('/institutions?keyword=abrigo')
    expect(await screen.findByText('1 instituição encontrada')).toBeInTheDocument()
  })

  it('card: nome com link para o perfil, cidade, endereço, telefone e campanhas ativas', async () => {
    renderPage()

    const card = within(await screen.findByRole('article', { name: 'Abrigo Esperança' }))
    expect(card.getByRole('link', { name: 'Abrigo Esperança' })).toHaveAttribute('href', '/users/owner-1')
    expect(card.getByText('Joinville/SC')).toBeInTheDocument()
    expect(card.getByText('Cuidamos de animais.')).toBeInTheDocument()
    expect(card.getByText('Rua XV, 100 - Centro - Joinville/SC')).toBeInTheDocument()
    expect(card.getByRole('link', { name: '(47) 98888-1111' })).toHaveAttribute('href', 'tel:47988881111')
    expect(card.getByText('2 campanhas ativas')).toBeInTheDocument()
  })

  it('"Ver no mapa" abre o Google Maps com o endereço em outra aba', async () => {
    renderPage()

    const card = within(await screen.findByRole('article', { name: 'Abrigo Esperança' }))
    const map = card.getByRole('link', { name: /ver no mapa/i })
    expect(map).toHaveAttribute('href', 'https://www.google.com/maps/search/?api=1&query=Rua%20XV%2C%20100%20-%20Centro%20-%20Joinville%2FSC')
    expect(map).toHaveAttribute('target', '_blank')
  })

  it('sem endereço não tem "Ver no mapa"; sem campanhas mostra o aviso', async () => {
    renderPage()

    const card = within(await screen.findByRole('article', { name: 'Creche Alegria' }))
    expect(card.queryByRole('link', { name: /ver no mapa/i })).toBeNull()
    expect(card.getByText('Nenhuma campanha ativa no momento')).toBeInTheDocument()
  })

  it('uma campanha ativa usa o singular', async () => {
    apiMock.mockResolvedValue([institution(1)])
    renderPage()

    expect(await screen.findByText('1 campanha ativa')).toBeInTheDocument()
  })

  it('lê a busca da URL', async () => {
    renderPage('/institutions?keyword=centro')

    await waitFor(() => expect(apiMock).toHaveBeenCalledWith('/institutions?keyword=centro'))
    expect(screen.getByLabelText('Buscar instituições')).toHaveValue('centro')
  })

  it('a busca só chama a API depois que a pessoa para de digitar', async () => {
    renderPage()
    await screen.findByText('2 instituições encontradas')
    apiMock.mockClear()

    await userEvent.type(screen.getByLabelText('Buscar instituições'), 'centro')

    await waitFor(() => expect(apiMock).toHaveBeenCalledWith('/institutions?keyword=centro'))
    expect(apiMock).not.toHaveBeenCalledWith('/institutions?keyword=c')
  })

  it('nenhuma instituição encontrada mostra a mensagem', async () => {
    apiMock.mockResolvedValue([])
    renderPage()

    expect(await screen.findByText('Nenhuma instituição encontrada. Tente outro nome, cidade ou bairro.')).toBeInTheDocument()
  })

  it('erro da API aparece com "Tentar novamente"', async () => {
    apiMock.mockRejectedValue(new ApiError(500, 'Servidor indisponível.'))
    renderPage()

    expect(await screen.findByRole('alert')).toHaveTextContent('Servidor indisponível.')

    apiMock.mockResolvedValue([institution()])
    await userEvent.click(screen.getByRole('button', { name: 'Tentar novamente' }))
    expect(await screen.findByText('1 instituição encontrada')).toBeInTheDocument()
  })
})
