import { beforeEach, describe, expect, it, vi } from 'vitest'
import { render, screen, waitFor } from '@testing-library/react'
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
import MyAdvertisementsPage from '../MyAdvertisementsPage'

function renderPage(routes: ApiRoutes, url = '/my-advertisements') {
  routeApi(apiMock, routes)
  render(
    <MemoryRouter initialEntries={[url]}>
      <Routes>
        <Route path="/my-advertisements" element={<MyAdvertisementsPage />} />
      </Routes>
    </MemoryRouter>,
  )
}

describe('MyAdvertisementsPage', () => {
  beforeEach(() => {
    apiMock.mockReset()
    auth.user = makeUser({ id: 'requester-1' })
  })

  describe('Meus pedidos', () => {
    it('mostra o pedido com o local de retirada, o contato e o agendamento', async () => {
      renderPage({ 'GET /item-requests/mine': [makeItemRequest()] })

      expect(await screen.findByRole('link', { name: 'Cadeira de rodas' })).toHaveAttribute('href', '/advertisements/ad-1')
      expect(screen.getByText('Rua XV, 100 - Centro - Joinville/SC')).toBeInTheDocument()
      expect(screen.getByRole('link', { name: '(47) 98888-1111' })).toHaveAttribute('href', 'tel:47988881111')
      expect(screen.getByText(/Agendado para/)).toBeInTheDocument()
      expect(screen.getByText('Pendente')).toBeInTheDocument()
    })

    it('antes do dono marcar a entrega, quem pediu só vê o aviso (sem "Item recebido")', async () => {
      renderPage({ 'GET /item-requests/mine': [makeItemRequest()] })

      expect(await screen.findByText('Aguardando o dono do anúncio marcar o item como entregue.')).toBeInTheDocument()
      expect(screen.queryByRole('button', { name: /Item recebido/ })).toBeNull()
    })

    it('depois do dono marcar a entrega, quem pediu confirma o recebimento (RF20)', async () => {
      const confirm = vi.fn()
      renderPage({
        'GET /item-requests/mine': [makeItemRequest({ deliveredAt: '2026-01-03T12:00:00Z' })],
        'POST /item-requests/req-1/confirm': confirm,
      })

      await userEvent.click(await screen.findByRole('button', { name: /Item recebido/ }))

      await waitFor(() => expect(confirm).toHaveBeenCalled())
    })

    it('reagendar usa o mesmo endpoint das doações, com o id do pedido', async () => {
      const reschedule = vi.fn()
      renderPage({
        'GET /item-requests/mine': [makeItemRequest({ scheduleStatus: 'Recusado', cancellationReason: 'Vou viajar' })],
        'POST /schedules': reschedule,
      })

      expect(await screen.findByText('Vou viajar')).toBeInTheDocument()
      await userEvent.click(screen.getByRole('button', { name: /Reagendar/ }))
      const date = new Date(Date.now() + 3 * 24 * 60 * 60 * 1000)
      const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16)
      await userEvent.type(screen.getByLabelText('Nova data e horário:'), local)
      await userEvent.click(screen.getByRole('button', { name: 'Confirmar reagendamento' }))

      await waitFor(() => expect(reschedule).toHaveBeenCalledWith(expect.objectContaining({ itemRequestId: 'req-1' })))
    })

    it('erro ao cancelar aparece na tela', async () => {
      renderPage({
        'GET /item-requests/mine': [makeItemRequest()],
        'POST /item-requests/req-1/cancel': new ApiError(400, 'Não é possível cancelar.'),
      })

      await userEvent.click(await screen.findByRole('button', { name: /Cancelar pedido/ }))

      expect(await screen.findByText('Não é possível cancelar.')).toBeInTheDocument()
    })

    it('pedido concluído não tem botões', async () => {
      renderPage({ 'GET /item-requests/mine': [makeItemRequest({ status: 'Concluida' })] })

      expect(await screen.findByText('Concluída')).toBeInTheDocument()
      expect(screen.queryByRole('button', { name: /Cancelar pedido/ })).toBeNull()
    })

    it('sem pedidos mostra o link para os anúncios', async () => {
      renderPage({ 'GET /item-requests/mine': [] })

      expect(await screen.findByRole('link', { name: 'Ver anúncios' })).toHaveAttribute('href', '/advertisements')
    })

    it('erro da API mostra "Tentar novamente"', async () => {
      renderPage({ 'GET /item-requests/mine': new ApiError(500, 'Servidor fora do ar.') })

      expect(await screen.findByRole('alert')).toHaveTextContent('Servidor fora do ar.')
    })
  })

  describe('Pedidos recebidos', () => {
    beforeEach(() => { auth.user = makeUser({ id: 'owner-1' }) })

    it('o dono vê quem pediu e pode pedir outra data, mas não confirma', async () => {
      const refuse = vi.fn()
      renderPage({
        'GET /advertisements/user/owner-1': [makeAdvertisement()],
        'GET /item-requests/advertisement/ad-1': [makeItemRequest({ viewerRole: 'Owner', donationMethod: 'Entrega', pickupAddress: null, requesterAddress: 'Rua A, 10 - Centro' })],
        'POST /schedules/sch-1/refuse': refuse,
      }, '/my-advertisements?tab=received')

      expect(await screen.findByRole('link', { name: 'João Silva' })).toHaveAttribute('href', '/users/requester-1')
      expect(screen.getByText('Rua A, 10 - Centro')).toBeInTheDocument()
      expect(screen.queryByRole('button', { name: /Item recebido/ })).toBeNull()

      await userEvent.click(screen.getByRole('button', { name: /Solicitar reagendamento/ }))
      await userEvent.type(screen.getByLabelText('Justificativa:'), 'Vou viajar')
      await userEvent.click(screen.getByRole('button', { name: 'Enviar solicitação' }))

      await waitFor(() => expect(refuse).toHaveBeenCalledWith({ reason: 'Vou viajar' }))
    })

    it('o dono marca o item como entregue (1ª confirmação)', async () => {
      const deliver = vi.fn()
      renderPage({
        'GET /advertisements/user/owner-1': [makeAdvertisement()],
        'GET /item-requests/advertisement/ad-1': [makeItemRequest({ viewerRole: 'Owner' })],
        'POST /item-requests/req-1/deliver': deliver,
      }, '/my-advertisements?tab=received')

      await userEvent.click(await screen.findByRole('button', { name: /Marcar como entregue/ }))

      await waitFor(() => expect(deliver).toHaveBeenCalled())
    })

    it('depois de marcar a entrega, o dono espera quem pediu confirmar', async () => {
      renderPage({
        'GET /advertisements/user/owner-1': [makeAdvertisement()],
        'GET /item-requests/advertisement/ad-1': [makeItemRequest({ viewerRole: 'Owner', deliveredAt: '2026-01-03T12:00:00Z' })],
      }, '/my-advertisements?tab=received')

      expect(await screen.findByText('Aguardando quem pediu confirmar o recebimento.')).toBeInTheDocument()
      expect(screen.queryByRole('button', { name: /Marcar como entregue/ })).toBeNull()
    })

    it('sem anúncios mostra o link para criar', async () => {
      renderPage({ 'GET /advertisements/user/owner-1': [] }, '/my-advertisements?tab=received')

      expect(await screen.findByRole('link', { name: 'Criar anúncio' })).toHaveAttribute('href', '/create-advertisement')
    })

    it('anúncio sem pedidos mostra a mensagem', async () => {
      renderPage({
        'GET /advertisements/user/owner-1': [makeAdvertisement()],
        'GET /item-requests/advertisement/ad-1': [],
      }, '/my-advertisements?tab=received')

      expect(await screen.findByText('Nenhum pedido neste anúncio.')).toBeInTheDocument()
    })

    it('trocar de aba busca os pedidos que eu fiz', async () => {
      renderPage({
        'GET /advertisements/user/owner-1': [],
        'GET /item-requests/mine': [],
      }, '/my-advertisements?tab=received')

      await userEvent.click(await screen.findByRole('tab', { name: 'Meus pedidos' }))

      expect(await screen.findByText('Você ainda não pediu nenhum item.')).toBeInTheDocument()
    })
  })
})
