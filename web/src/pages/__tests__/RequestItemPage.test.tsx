import { beforeEach, describe, expect, it, vi } from 'vitest'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { api, ApiError } from '../../lib/api'
import { routeApi, type Routes as ApiRoutes } from '../../test/apiMock'
import { makeAdvertisement, makeItemRequest, makeUser } from '../../test/factories'
import type { UserProfile } from '../../types'

vi.mock('../../lib/api', async orig => ({ ...(await orig<typeof import('../../lib/api')>()), api: vi.fn() }))
const apiMock = vi.mocked(api)
const auth = vi.hoisted(() => ({ user: null as UserProfile | null }))
vi.mock('../../auth/AuthContext', () => ({ useAuth: () => auth }))
import RequestItemPage from '../RequestItemPage'
import type { Advertisement } from '../../types'

function renderPage(ad: Advertisement | ApiError, extra: ApiRoutes = {}) {
  routeApi(apiMock, { 'GET /advertisements/ad-1': ad, ...extra })
  render(
    <MemoryRouter initialEntries={['/advertisements/ad-1/request']}>
      <Routes>
        <Route path="/advertisements/:id/request" element={<RequestItemPage />} />
        <Route path="/my-advertisements" element={<p>Meus pedidos</p>} />
      </Routes>
    </MemoryRouter>,
  )
}

const tomorrow = () => {
  const d = new Date(Date.now() + 24 * 60 * 60 * 1000)
  d.setHours(10, 0, 0, 0)
  return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 16)
}

async function fillBasics(quantity = '1') {
  await userEvent.type(await screen.findByLabelText('Quantidade de cadeira de rodas'), quantity)
  fireEvent.change(screen.getByLabelText('Data e horário'), { target: { value: tomorrow() } })
}

const submit = () => userEvent.click(screen.getByRole('button', { name: 'Confirmar pedido' }))

describe('RequestItemPage', () => {
  beforeEach(() => {
    apiMock.mockReset()
    auth.user = makeUser({ id: 'requester-1' })
  })

  it('anúncio só de coleta: mostra onde buscar, envia o pedido e vai para "Meus pedidos"', async () => {
    const create = vi.fn().mockReturnValue(makeItemRequest())
    renderPage(makeAdvertisement(), { 'POST /item-requests': create })
    await fillBasics()

    expect(screen.getByText('Rua XV, 100 - Centro - Joinville/SC')).toBeInTheDocument()
    expect(screen.queryByText('Deseja se identificar?')).toBeNull() // pedido nunca é anônimo
    await submit()

    expect(create).toHaveBeenCalledWith({
      advertisementId: 'ad-1', quantity: 1, notes: undefined, donationMethod: 'Coleta',
      scheduleDate: new Date(tomorrow()).toISOString(),
    })
    expect(await screen.findByText('Meus pedidos')).toBeInTheDocument()
  })

  it('não deixa pedir mais do que o disponível', async () => {
    renderPage(makeAdvertisement({ availableAmount: 2 }))
    await fillBasics('3')

    await submit()

    expect(await screen.findByText('Há só 2 disponível(is).')).toBeInTheDocument()
  })

  it('coleta ou entrega: precisa escolher e, na entrega, informar o endereço', async () => {
    const create = vi.fn().mockReturnValue(makeItemRequest())
    renderPage(makeAdvertisement({ receiveOption: 'ColetaOuEntrega' }), { 'POST /item-requests': create })
    await fillBasics()

    await submit()
    expect(await screen.findByText('Escolha como você quer receber.')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('radio', { name: /Entrega/ }))
    await submit()
    expect(await screen.findByText('O CEP deve ter 8 dígitos.')).toBeInTheDocument()

    await userEvent.type(screen.getByLabelText('CEP'), '89201000')
    await userEvent.type(screen.getByLabelText('Rua'), 'Rua A')
    await userEvent.type(screen.getByLabelText('Bairro'), 'Centro')
    await userEvent.type(screen.getByLabelText('Número'), '10')
    await submit()

    await waitFor(() => expect(create).toHaveBeenCalledWith(expect.objectContaining({
      donationMethod: 'Entrega', requesterCep: '89201000', requesterStreet: 'Rua A', requesterNeighborhood: 'Centro', requesterNumber: '10',
    })))
  })

  it('erro da API aparece no formulário', async () => {
    renderPage(makeAdvertisement(), { 'POST /item-requests': new ApiError(400, 'Este item esgotou.') })
    await fillBasics()

    await submit()

    expect(await screen.findByRole('alert')).toHaveTextContent('Este item esgotou.')
  })

  it('o dono não pode pedir o próprio item', async () => {
    auth.user = makeUser({ id: 'owner-1' })
    renderPage(makeAdvertisement())

    expect(await screen.findByText('Você não pode pedir o seu próprio item.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Confirmar pedido' })).toBeNull()
  })

  it('anúncio inexistente mostra o erro', async () => {
    renderPage(new ApiError(404, 'Anúncio não encontrado.'))

    expect(await screen.findByRole('alert')).toHaveTextContent('Anúncio não encontrado.')
  })

  it('mostra o resumo do anúncio ao lado, como na doação', async () => {
    renderPage(makeAdvertisement())

    const resumo = await screen.findByRole('complementary', { name: 'Resumo do anúncio' })
    expect(resumo).toHaveTextContent('Abrigo Esperança · Joinville/SC')
    expect(resumo).toHaveTextContent('2 de 3 cadeira de rodas disponíveis')
    expect(resumo).toHaveTextContent('Coleta')
  })
})
