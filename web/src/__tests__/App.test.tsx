import { beforeEach, describe, expect, it, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import App from '../App'
import { api } from '../lib/api'
import { routeApi } from '../test/apiMock'

vi.mock('../lib/api', async orig => ({ ...(await orig<typeof import('../lib/api')>()), api: vi.fn() }))
const apiMock = vi.mocked(api)

// teste de "fumaça": o app inteiro sobe e cada rota leva à página certa
describe('App (rotas)', () => {
  beforeEach(() => {
    apiMock.mockReset()
    routeApi(apiMock, { 'GET /campaigns/closest-to-goal?limit=3': [], 'GET /campaigns': [], 'GET /advertisements': [] })
  })

  it('"/" abre a home', async () => {
    window.history.pushState({}, '', '/')
    render(<App />)

    expect(await screen.findByText(/Pequenos gestos/)).toBeInTheDocument()
  })

  it('rota protegida sem login manda para o login', async () => {
    window.history.pushState({}, '', '/my-donations')
    render(<App />)

    expect(await screen.findByRole('button', { name: /entrar/i })).toBeInTheDocument()
  })

  it('"/advertisements" abre a lista de anúncios', async () => {
    window.history.pushState({}, '', '/advertisements')
    render(<App />)

    expect(await screen.findByRole('heading', { level: 1, name: 'Anúncios' })).toBeInTheDocument()
  })

  it('"/forgot-password" abre a recuperação de senha', async () => {
    window.history.pushState({}, '', '/forgot-password')
    render(<App />)

    expect(await screen.findByRole('heading', { name: 'Esqueceu a senha?' })).toBeInTheDocument()
  })

  it('ao trocar de página, volta para o topo', async () => {
    window.history.pushState({}, '', '/')
    render(<App />)
    await screen.findByText(/Pequenos gestos/)
    vi.mocked(window.scrollTo).mockClear()

    await userEvent.click(screen.getByRole('link', { name: 'Como funciona?' }))

    await screen.findByRole('heading', { level: 1, name: 'Como funciona?' })
    expect(window.scrollTo).toHaveBeenCalledWith(0, 0)
  })

  it('rota desconhecida volta para a home', async () => {
    window.history.pushState({}, '', '/nao-existe')
    render(<App />)

    expect(await screen.findByText(/Pequenos gestos/)).toBeInTheDocument()
  })

  it.each([
    ['/how-it-works', 'Como funciona?'],
    ['/privacy', 'Política de Privacidade'],
    ['/terms', 'Termos de Uso'],
  ])('"%s" abre a página "%s" (links do rodapé)', async (path, title) => {
    window.history.pushState({}, '', path)
    render(<App />)

    expect(await screen.findByRole('heading', { level: 1, name: title })).toBeInTheDocument()
  })
})
