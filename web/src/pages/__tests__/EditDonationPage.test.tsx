import { beforeEach, describe, expect, it, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { EditDonationPage } from '../DonatePage'
import { api, ApiError } from '../../lib/api'
import { routeApi, type Routes as ApiRoutes } from '../../test/apiMock'
import { makeCampaign, makeDonation, makeUser } from '../../test/factories'
import type { Donation, UserProfile } from '../../types'

vi.mock('../../lib/api', async orig => ({ ...(await orig<typeof import('../../lib/api')>()), api: vi.fn() }))
const apiMock = vi.mocked(api)
const auth = vi.hoisted(() => ({ user: null as UserProfile | null }))
vi.mock('../../auth/AuthContext', () => ({ useAuth: () => auth }))

// doação do usuário logado (doador-1), pendente, numa campanha só de entrega
const myDonation = (over: Partial<Donation> = {}) =>
  makeDonation({ userId: 'doador-1', quantity: 2, notes: 'casacos M', ...over })

function renderPage(donation: Donation | ApiError, extra: ApiRoutes = {}) {
  routeApi(apiMock, { 'GET /donations/don-1': donation, 'GET /campaigns/camp-1': makeCampaign(), ...extra })
  render(
    <MemoryRouter initialEntries={['/donations/don-1/edit']}>
      <Routes>
        <Route path="/donations/:id/edit" element={<EditDonationPage />} />
        <Route path="/my-donations" element={<p>Minhas doações</p>} />
      </Routes>
    </MemoryRouter>,
  )
}

const save = () => userEvent.click(screen.getByRole('button', { name: 'Salvar alterações' }))

describe('EditDonationPage', () => {
  beforeEach(() => {
    apiMock.mockReset()
    auth.user = makeUser({ id: 'doador-1' })
  })

  it('abre o formulário já preenchido e sem a data (ela muda pelo reagendamento)', async () => {
    renderPage(myDonation())

    expect(await screen.findByRole('heading', { name: 'Editar doação' })).toBeInTheDocument()
    expect(screen.getByLabelText('Quantidade de agasalhos')).toHaveValue(2)
    expect(screen.getByLabelText('Observação (opcional)')).toHaveValue('casacos M')
    expect(screen.queryByLabelText('Data e horário')).toBeNull()
  })

  it('salva com PUT e volta para "Minhas doações"', async () => {
    const update = vi.fn().mockReturnValue(myDonation({ quantity: 5 }))
    renderPage(myDonation(), { 'PUT /donations/don-1': update })

    const quantity = await screen.findByLabelText('Quantidade de agasalhos')
    await userEvent.clear(quantity)
    await userEvent.type(quantity, '5')
    await save()

    expect(update).toHaveBeenCalledWith({
      quantity: 5, notes: 'casacos M', donationMethod: 'Entrega', isAnonymous: false,
    })
    expect(await screen.findByText('Minhas doações')).toBeInTheDocument()
  })

  it('coleta: vem com o endereço de retirada preenchido', async () => {
    renderPage(
      myDonation({ donationMethod: 'Coleta', donorCep: '89201000', donorStreet: 'Rua A', donorNeighborhood: 'Centro', donorNumber: '10' }),
      { 'GET /campaigns/camp-1': makeCampaign({ receiveOption: 'ColetaOuEntrega' }) },
    )

    expect(await screen.findByLabelText('CEP')).toHaveValue('89201-000')
    expect(screen.getByLabelText('Rua')).toHaveValue('Rua A')
    expect(screen.getByRole('radio', { name: /^Coleta/ })).toHaveAttribute('aria-checked', 'true')
  })

  it('doação de outra pessoa não pode ser editada', async () => {
    renderPage(myDonation({ userId: 'outra-pessoa' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Só quem fez a doação pode editá-la.')
    expect(screen.queryByRole('button', { name: 'Salvar alterações' })).toBeNull()
  })

  it('doação que não está pendente não pode ser editada', async () => {
    renderPage(myDonation({ status: 'Concluida' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Só doações pendentes podem ser editadas.')
  })

  it('campanha encerrada: a doação não pode mais ser editada', async () => {
    renderPage(myDonation(), { 'GET /campaigns/camp-1': makeCampaign({ isActive: false }) })

    expect(await screen.findByRole('alert')).toHaveTextContent('Esta campanha não está mais recebendo doações.')
  })

  it('erro ao carregar a doação', async () => {
    renderPage(new ApiError(404, 'Doação não encontrada.'))

    expect(await screen.findByRole('alert')).toHaveTextContent('Doação não encontrada.')
  })

  it('erro da API ao salvar aparece no fim do formulário', async () => {
    renderPage(myDonation(), { 'PUT /donations/don-1': new ApiError(400, 'Esta campanha não está mais recebendo doações.') })
    await screen.findByLabelText('Quantidade de agasalhos')

    await save()

    expect(await screen.findByText('Esta campanha não está mais recebendo doações.')).toBeInTheDocument()
  })
})
