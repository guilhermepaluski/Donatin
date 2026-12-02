import { beforeEach, describe, expect, it, vi } from 'vitest'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import AdvertisementsPage from '../AdvertisementsPage'
import { api, ApiError } from '../../lib/api'
import { makeAdvertisement, makePage } from '../../test/factories'

vi.mock('../../lib/api', async orig => ({ ...(await orig<typeof import('../../lib/api')>()), api: vi.fn() }))
const apiMock = vi.mocked(api)

const renderPage = (url = '/advertisements') => render(<MemoryRouter initialEntries={[url]}><AdvertisementsPage /></MemoryRouter>)

describe('AdvertisementsPage', () => {
  beforeEach(() => {
    apiMock.mockReset()
    apiMock.mockResolvedValue(makePage([makeAdvertisement({ id: 'a' }), makeAdvertisement({ id: 'b', availableAmount: 1 })]))
  })

  it('mostra os anúncios com a quantidade disponível', async () => {
    renderPage()

    expect(await screen.findByText('2 anúncios encontrados')).toBeInTheDocument()
    expect(screen.getByText(/disponíveis$/)).toBeInTheDocument()
    expect(screen.getByText(/disponível$/)).toBeInTheDocument()
    expect(screen.getAllByRole('link', { name: /Cadeira de rodas/ })[0]).toHaveAttribute('href', '/advertisements/a')
  })

  it('usa o singular quando há só um', async () => {
    apiMock.mockResolvedValue(makePage([makeAdvertisement()]))
    renderPage()

    expect(await screen.findByText('1 anúncio encontrado')).toBeInTheDocument()
  })

  it('filtra por categoria e texto pela URL', async () => {
    renderPage('/advertisements?category=Lazer&keyword=cadeira')

    await waitFor(() => expect(apiMock).toHaveBeenCalledWith('/advertisements?category=Lazer&keyword=cadeira'))
    expect(screen.getByRole('button', { name: 'Lazer' })).toHaveAttribute('aria-pressed', 'true')
  })

  it('clicar numa categoria chama a API com o filtro', async () => {
    renderPage()

    await userEvent.click(screen.getByRole('button', { name: 'Roupas' }))

    await waitFor(() => expect(apiMock).toHaveBeenLastCalledWith('/advertisements?category=Roupas'))
  })

  it('sem resultados mostra a mensagem e o botão de novo anúncio', async () => {
    apiMock.mockResolvedValue(makePage([]))
    renderPage()

    expect(await screen.findByText(/Nenhum item disponível/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Novo anúncio/ })).toHaveAttribute('href', '/create-advertisement')
  })

  it('erro da API aparece com "Tentar novamente"', async () => {
    apiMock.mockRejectedValue(new ApiError(500, 'Servidor indisponível.'))
    renderPage()

    expect(await screen.findByRole('alert')).toHaveTextContent('Servidor indisponível.')
    expect(screen.getByRole('button', { name: 'Tentar novamente' })).toBeInTheDocument()
  })

  it('mostra o total e navega entre as páginas', async () => {
    apiMock.mockResolvedValue(makePage([makeAdvertisement()], { totalCount: 45, totalPages: 2 }))
    renderPage()

    expect(await screen.findByText('45 anúncios encontrados')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Página 1' })).toHaveAttribute('aria-current', 'page')

    await userEvent.click(screen.getByRole('button', { name: 'Próxima página' }))
    await waitFor(() => expect(apiMock).toHaveBeenLastCalledWith('/advertisements?page=2'))
  })

  it('trocar o filtro volta para a primeira página', async () => {
    renderPage('/advertisements?page=3')
    await waitFor(() => expect(apiMock).toHaveBeenCalledWith('/advertisements?page=3'))

    await userEvent.click(screen.getByRole('button', { name: 'Roupas' }))

    await waitFor(() => expect(apiMock).toHaveBeenLastCalledWith('/advertisements?category=Roupas'))
  })

  it('com uma página só, não mostra a paginação', async () => {
    renderPage()

    await screen.findByText('2 anúncios encontrados')
    expect(screen.queryByRole('navigation', { name: 'Paginação' })).not.toBeInTheDocument()
  })
})
