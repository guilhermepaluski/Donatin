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
import CreateAdvertisementPage, { EditAdvertisementPage } from '../CreateAdvertisementPage'

function renderPage(url: string, routes: ApiRoutes = {}) {
  routeApi(apiMock, routes)
  render(
    <MemoryRouter initialEntries={[url]}>
      <Routes>
        <Route path="/create-advertisement" element={<CreateAdvertisementPage />} />
        <Route path="/advertisements/:id/edit" element={<EditAdvertisementPage />} />
        <Route path="/advertisements/:id" element={<p>Página do anúncio</p>} />
      </Routes>
    </MemoryRouter>,
  )
}

async function fillAbout() {
  await userEvent.type(screen.getByLabelText('Título'), 'Cadeira de rodas')
  await userEvent.type(screen.getByLabelText('Descrição'), 'Usada, em bom estado.')
  await userEvent.selectOptions(screen.getByLabelText('Categoria'), 'Outros')
  await userEvent.type(screen.getByLabelText('Qual é o item'), 'cadeira de rodas')
  await userEvent.type(screen.getByLabelText('Quantidade disponível'), '2')
}

const publish = () => userEvent.click(screen.getByRole('button', { name: 'Publicar anúncio' }))

describe('CreateAdvertisementPage', () => {
  beforeEach(() => {
    apiMock.mockReset()
    auth.user = makeUser({ id: 'owner-1' })
  })

  it('campos vazios mostram os erros e não chamam a API', async () => {
    renderPage('/create-advertisement')

    await publish()

    expect(await screen.findByText('Informe o título do anúncio.')).toBeInTheDocument()
    expect(screen.getByText('Selecione uma categoria.')).toBeInTheDocument()
    expect(apiMock).not.toHaveBeenCalled()
  })

  it('coleta (padrão) exige o endereço de retirada', async () => {
    renderPage('/create-advertisement')
    await fillAbout()

    await publish()

    expect(await screen.findByText('O CEP deve ter 8 dígitos.')).toBeInTheDocument()
    expect(screen.getByText('O estado deve ter 2 letras (ex.: SC)')).toBeInTheDocument()
    expect(apiMock).not.toHaveBeenCalled()
  })

  it('só entrega: publica sem endereço e abre o anúncio criado', async () => {
    const create = vi.fn().mockReturnValue(makeAdvertisement({ id: 'novo' }))
    renderPage('/create-advertisement', { 'POST /advertisements': create })
    await fillAbout()

    await userEvent.click(screen.getByRole('radio', { name: /^Entrega/ }))
    expect(screen.queryByText('Endereço de retirada')).toBeNull()
    await publish()

    expect(create).toHaveBeenCalledWith({
      title: 'Cadeira de rodas', description: 'Usada, em bom estado.', category: 'Outros', item: 'cadeira de rodas',
      quantity: 2, receiveOption: 'Entrega', imageUrl: undefined,
    })
    expect(await screen.findByText('Página do anúncio')).toBeInTheDocument()
  })

  it('coleta: envia o endereço de retirada só com dígitos no CEP', async () => {
    const create = vi.fn().mockReturnValue(makeAdvertisement())
    renderPage('/create-advertisement', { 'POST /advertisements': create })
    await fillAbout()

    await userEvent.type(screen.getByLabelText('CEP'), '89201000')
    await userEvent.type(screen.getByLabelText('Número'), '100')
    await userEvent.type(screen.getByLabelText('Rua'), 'Rua XV')
    await userEvent.type(screen.getByLabelText('Bairro'), 'Centro')
    await userEvent.type(screen.getByLabelText('Cidade'), 'Joinville')
    await userEvent.type(screen.getByLabelText('UF'), 'sc')
    await publish()

    await waitFor(() => expect(create).toHaveBeenCalledWith(expect.objectContaining({
      receiveOption: 'Coleta', pickupCep: '89201000', pickupStreet: 'Rua XV', pickupCity: 'Joinville', pickupUf: 'SC',
    })))
  })

  it('erro de campo vindo da API aparece no campo', async () => {
    renderPage('/create-advertisement', { 'POST /advertisements': new ApiError(400, 'Dados inválidos.', { title: 'Título inválido.' }) })
    await fillAbout()
    await userEvent.click(screen.getByRole('radio', { name: /^Entrega/ }))

    await publish()

    expect(await screen.findByText('Título inválido.')).toBeInTheDocument()
  })

  it('editar: vem preenchido e salva com PUT', async () => {
    const update = vi.fn().mockReturnValue(makeAdvertisement())
    renderPage('/advertisements/ad-1/edit', { 'GET /advertisements/ad-1': makeAdvertisement(), 'PUT /advertisements/ad-1': update })

    expect(await screen.findByLabelText('Título')).toHaveValue('Cadeira de rodas')
    expect(screen.getByLabelText('CEP')).toHaveValue('89201-000')
    await userEvent.click(screen.getByRole('button', { name: 'Salvar alterações' }))

    await waitFor(() => expect(update).toHaveBeenCalledWith(expect.objectContaining({ title: 'Cadeira de rodas', quantity: 3 })))
  })

  it('editar: outro usuário não pode', async () => {
    auth.user = makeUser({ id: 'outro' })
    renderPage('/advertisements/ad-1/edit', { 'GET /advertisements/ad-1': makeAdvertisement() })

    expect(await screen.findByRole('alert')).toHaveTextContent('Só quem criou o anúncio pode editá-lo.')
  })

  it('editar: anúncio encerrado não pode', async () => {
    renderPage('/advertisements/ad-1/edit', { 'GET /advertisements/ad-1': makeAdvertisement({ isActive: false }) })

    expect(await screen.findByRole('alert')).toHaveTextContent('Este anúncio foi encerrado')
  })

  it('editar: anúncio inexistente mostra o erro', async () => {
    renderPage('/advertisements/ad-1/edit', { 'GET /advertisements/ad-1': new ApiError(404, 'Anúncio não encontrado.') })

    expect(await screen.findByRole('alert')).toHaveTextContent('Anúncio não encontrado.')
  })
})
