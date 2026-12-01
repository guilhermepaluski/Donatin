import { beforeEach, describe, expect, it, vi } from 'vitest'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { api, ApiError } from '../../lib/api'
import { routeApi, type Routes as ApiRoutes } from '../../test/apiMock'
import { makeAdvertisement, makeUser } from '../../test/factories'
import type { UserProfile } from '../../types'

vi.mock('../../lib/api', async orig => ({ ...(await orig<typeof import('../../lib/api')>()), api: vi.fn() }))
const apiMock = vi.mocked(api)
const auth = vi.hoisted(() => ({ user: null as UserProfile | null }))
vi.mock('../../auth/AuthContext', () => ({ useAuth: () => auth }))
import AdvertisementDetailsPage from '../AdvertisementDetailsPage'

function renderPage(routes: ApiRoutes) {
  routeApi(apiMock, routes)
  render(
    <MemoryRouter initialEntries={['/advertisements/ad-1']}>
      <Routes>
        <Route path="/advertisements/:id" element={<AdvertisementDetailsPage />} />
      </Routes>
    </MemoryRouter>,
  )
}

describe('AdvertisementDetailsPage', () => {
  beforeEach(() => {
    apiMock.mockReset()
    auth.user = makeUser({ id: 'requester-1' })
    vi.restoreAllMocks()
  })

  it('mostra os dados do anúncio e o local de retirada', async () => {
    renderPage({ 'GET /advertisements/ad-1': makeAdvertisement() })

    expect(await screen.findByRole('heading', { level: 1, name: 'Cadeira de rodas' })).toBeInTheDocument()
    expect(screen.getByText('2 de 3 cadeira de rodas')).toBeInTheDocument()
    expect(screen.getByText('Rua XV, 100 - Centro - Joinville/SC')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Abrigo Esperança' })).toHaveAttribute('href', '/users/owner-1')
  })

  it('outro usuário: "Pedir este item" leva para o formulário', async () => {
    renderPage({ 'GET /advertisements/ad-1': makeAdvertisement() })

    expect(await screen.findByRole('link', { name: 'Pedir este item' })).toHaveAttribute('href', '/advertisements/ad-1/request')
  })

  it('item esgotado: botão desativado e aviso', async () => {
    renderPage({ 'GET /advertisements/ad-1': makeAdvertisement({ isSoldOut: true, availableAmount: 0 }) })

    expect(await screen.findByRole('button', { name: 'Pedir este item' })).toBeDisabled()
    expect(screen.getByText('Este item esgotou.')).toBeInTheDocument()
  })

  it('dono: vê editar e encerrar, e encerrar chama o DELETE', async () => {
    auth.user = makeUser({ id: 'owner-1' })
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    const close = vi.fn()
    renderPage({ 'GET /advertisements/ad-1': makeAdvertisement(), 'DELETE /advertisements/ad-1': close })

    expect(await screen.findByRole('link', { name: /Editar anúncio/ })).toHaveAttribute('href', '/advertisements/ad-1/edit')
    expect(screen.queryByRole('link', { name: 'Pedir este item' })).toBeNull()
    await userEvent.click(screen.getByRole('button', { name: /Encerrar anúncio/ }))

    await waitFor(() => expect(close).toHaveBeenCalled())
  })

  it('erro ao encerrar aparece na tela', async () => {
    auth.user = makeUser({ id: 'owner-1' })
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    renderPage({ 'GET /advertisements/ad-1': makeAdvertisement(), 'DELETE /advertisements/ad-1': new ApiError(500, 'Servidor fora do ar.') })

    await userEvent.click(await screen.findByRole('button', { name: /Encerrar anúncio/ }))

    expect(await screen.findByText('Servidor fora do ar.')).toBeInTheDocument()
  })

  it('anúncio só com entrega não mostra local de retirada', async () => {
    renderPage({ 'GET /advertisements/ad-1': makeAdvertisement({ receiveOption: 'Entrega', pickupAddress: null }) })

    await screen.findByRole('heading', { level: 1 })
    expect(screen.queryByText('Local de retirada:')).toBeNull()
  })

  it('erro da API mostra a mensagem', async () => {
    renderPage({ 'GET /advertisements/ad-1': new ApiError(404, 'Anúncio não encontrado.') })

    expect(await screen.findByRole('alert')).toHaveTextContent('Anúncio não encontrado.')
  })

  it('"Ver no mapa" abre o Google Maps com o local de retirada', async () => {
    renderPage({ 'GET /advertisements/ad-1': makeAdvertisement() })

    expect(await screen.findByRole('link', { name: 'Ver no mapa' }))
      .toHaveAttribute('href', 'https://www.google.com/maps/search/?api=1&query=Rua%20XV%2C%20100%20-%20Centro%20-%20Joinville%2FSC')
  })
})
